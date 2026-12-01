using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Api.Health;
using KodaEWallet.Api.Middlewares;
using KodaEWallet.Api.Observability;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Infrastructure;
using KodaEWallet.Infrastructure.Identity;
using KodaEWallet.Infrastructure.Persistence;
using KodaEWallet.Infrastructure.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddDataProtection();

builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<IWalletService, WalletService>();
builder.Services.AddScoped<IPaymentMethodService, PaymentMethodService>();
builder.Services.AddScoped<IAuditService, AuditService>();

builder.Services.AddHealthChecks()
	.AddCheck<DatabaseHealthCheck>("database", failureStatus: HealthStatus.Unhealthy, tags: ["ready", "db"])
	.AddCheck<RedisHealthCheck>("redis", failureStatus: HealthStatus.Degraded, tags: ["ready", "cache"]);

var jwtOption = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
	?? throw new InvalidOperationException("Konfigurasi JWT belum tersedia");
if (string.IsNullOrWhiteSpace(jwtOption.Issuer)) throw new InvalidOperationException("Jwt:Issuer wajib diisi");
if (string.IsNullOrWhiteSpace(jwtOption.Audience)) throw new InvalidOperationException("Jwt:Audience wajib diisi");
if (jwtOption.AccessTokenMinutes is < 1 or > 60) throw new InvalidOperationException("Jwt:AccessTokenMinutes harus antara 1 - 60");
if (string.IsNullOrWhiteSpace(jwtOption.SigningKeyBase64)) throw new InvalidOperationException("Jwt:SigningKeyBase64 belum diisi (pakai user-secrets atau env Jwt__SigningKeyBase64)");

byte[] signingKeyBytes;
try
{
	signingKeyBytes = Convert.FromBase64String(jwtOption.SigningKeyBase64);
}
catch (FormatException e)
{
	throw new InvalidOperationException("Jwt:SigningKeyBase64 bukan Base64 yang valid", e);
}
if (signingKeyBytes.Length < 32) throw new InvalidOperationException("Jwt signing key minimal 32 byte (HS256)");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
	options.AddPolicy("ReactClient", policy => 
									policy.WithOrigins(allowedOrigins)
											.AllowAnyHeader()
											.AllowAnyMethod()
											.WithExposedHeaders(CorrelationIdMiddleware.HeaderName, "X-Idempotent-Replayed"));
});

static RateLimitPartition<string> PerIp(HttpContext context, string name, int limit, TimeSpan window) =>
	RateLimitPartition.GetFixedWindowLimiter(
		$"{name}:{context.Connection.RemoteIpAddress}",
		_ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = window, QueueLimit = 0, AutoReplenishment = true });

builder.Services.AddRateLimiter(options =>
{
	options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

	options.AddPolicy("auth-login", context => PerIp(context, "login", 10, TimeSpan.FromMinutes(1)));
	options.AddPolicy("auth-register", context => PerIp(context, "register", 5, TimeSpan.FromMinutes(10)));
	options.AddPolicy("auth-password", context => PerIp(context, "password", 5, TimeSpan.FromMinutes(10)));

	options.AddPolicy("wallet-transactions", context => RateLimitPartition.GetFixedWindowLimiter(
		$"wallet:{context.User.FindFirstValue("sub") ?? context.Connection.RemoteIpAddress?.ToString()}",
		_ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

	options.OnRejected = async (context, ct) =>
	{
		context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
		await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
		{
			Status = StatusCodes.Status429TooManyRequests,
			Title = "Terlalu banyak permintaan. Coba lagi sebentar lagi"
		}, ct);
	};
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(option =>
	{
		option.MapInboundClaims = false;
		option.IncludeErrorDetails = false;
		option.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidIssuer = jwtOption.Issuer,
			ValidateAudience = true,
			ValidAudience = jwtOption.Audience,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
			RequireSignedTokens = true,
			ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
			ValidateLifetime = true,
			RequireExpirationTime = true,
			ClockSkew = TimeSpan.Zero,
			NameClaimType = JwtRegisteredClaimNames.Name,
			RoleClaimType = "role"
		};
		option.Events = new JwtBearerEvents
		{
			OnTokenValidated = async context =>
			{
				var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
				long id = context.Principal!.GetUserId();
				bool active = await db.Users.AnyAsync(u => u.Id == id && u.Status == UserStatus.Active);
				if (!active)
				{
					context.Fail("Akun tidak aktif");
				}
			}
		};
	});

builder.Services.AddAuthorizationBuilder()
	.AddPolicy(AppPolicies.CanManageUsers, policy => policy.RequireRole(AppRoles.Admin))
	.AddPolicy(AppPolicies.CanUseWallet, policy => policy.RequireRole(AppRoles.Customer));

var app = builder.Build();

if (app.Environment.IsEnvironment("Testing"))
{
	using (IServiceScope scope = app.Services.CreateScope())
	{
		var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		if (db.Database.IsRelational() && db.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
		{
			await db.Database.EnsureCreatedAsync();
		}
		else
		{
			await db.Database.MigrateAsync();
		}
	}
	await DbSeeder.SeedRolesAsync(app.Services);
	await DbSeeder.SeedDevelopmentDataAsync(app.Services, app.Configuration);
}
else if (app.Environment.IsDevelopment())
{
	using (IServiceScope scope = app.Services.CreateScope())
	{
		await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
	}
	await DbSeeder.SeedRolesAsync(app.Services);
	await DbSeeder.SeedDevelopmentDataAsync(app.Services, app.Configuration);
} else
{
	await DbSeeder.SeedRolesAsync(app.Services);
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference(options => options.Title = "KodaEWallet API");
}
else if (!app.Environment.IsEnvironment("Testing"))
{
	app.UseHttpsRedirection();
}


app.UseCors("ReactClient");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
	ResultStatusCodes =
	{
		[HealthStatus.Healthy] = StatusCodes.Status200OK,
		[HealthStatus.Degraded] = StatusCodes.Status200OK,
		[HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
	},
	ResponseWriter = async (context, report) =>
	{
		context.Response.ContentType = "application/json; charset=utf-8";
		var payload = new
		{
			status = report.Status.ToString(),
			correlationId = context.Items[CorrelationIdMiddleware.ItemKey]?.ToString(),
			totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
			checks = report.Entries.ToDictionary(
				e => e.Key,
				e => new
				{
					status = e.Value.Status.ToString(),
					description = e.Value.Description,
					durationMs = Math.Round(e.Value.Duration.TotalMilliseconds, 2)
				})
		};
		await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
	}
});

app.MapControllers();

app.Run();

public partial class Program { }
