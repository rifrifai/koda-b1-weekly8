using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Resilience;
using KodaEWallet.Application.Services;
using KodaEWallet.Infrastructure.Caching;
using KodaEWallet.Infrastructure.External;
using KodaEWallet.Infrastructure.Identity;
using KodaEWallet.Infrastructure.Persistence;
using KodaEWallet.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
// using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace KodaEWallet.Infrastructure;

public static class DependencyInjection
{
	public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
	{
		string provider = configuration["Database:Provider"] ?? "SqlServer";
		if (!string.Equals(provider, "Custom", StringComparison.OrdinalIgnoreCase))
		{
			string? connectionString = configuration.GetConnectionString("Default");
			if (string.IsNullOrWhiteSpace(connectionString))
			{
				throw new InvalidOperationException("ConnectionStrings:Default belum diisi (pakai user-secrets atau env ConnectionStrings__Default)");
			}

			services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
		}

		services.AddScoped<IUnitOfWork, UnitOfWork>();
		services.AddScoped<IWalletRepository, WalletRepository>();
		services.AddScoped<ITransactionRepository, TransactionRepository>();
		services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
		services.AddScoped<IAuditRepository, AuditRepository>();
		services.AddScoped<IUserRepository, UserRepository>();
		services.AddScoped<IIdempotencyStore, IdempotencyStore>();

		services.AddMemoryCache();
		services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));

		bool redisEnabled = configuration.GetValue("Redis:Enabled", true);
		string? redisConnection = configuration.GetConnectionString("Redis");
		if (redisEnabled && !string.IsNullOrWhiteSpace(redisConnection))
		{
			services.AddSingleton<IConnectionMultiplexer>(sp =>
			{
				var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("RedisConnection");
				var configOptions = ConfigurationOptions.Parse(redisConnection);
				configOptions.AbortOnConnectFail = false;
				configOptions.ConnectTimeout = 1500;
				configOptions.SyncTimeout = 1500;
				var mux = ConnectionMultiplexer.Connect(configOptions);
				if (!mux.IsConnected)
				{
					logger.LogWarning("Redis tidak terhubung saat startup ({RedisConnection}). Aplikasi berjalan dengan fallback in-memory cache.", redisConnection);
				}
				return mux;
			});
		}

		services.AddSingleton<ICacheService>(sp => 
			new RedisCacheService(
				sp.GetService<IConnectionMultiplexer>(),
				sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
				sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RedisOptions>>(),
				sp.GetRequiredService<ILogger<RedisCacheService>>()));

		services.Configure<ResilienceOptions>(configuration.GetSection(ResilienceOptions.SectionName));
		services.AddSingleton<ResiliencePolicy>();
		services.AddScoped<IPaymentGatewayClient, SimulatedPaymentGatewayClient>();

		services.AddIdentityCore<AppUser>(options =>
			{
				options.User.RequireUniqueEmail = true;
				options.Password.RequiredLength = 8;
				options.Password.RequireDigit = true;
				options.Password.RequireUppercase = true;
				options.Password.RequireLowercase = true;
				options.Password.RequireNonAlphanumeric = false;
			})
			.AddRoles<IdentityRole<long>>()
			.AddEntityFrameworkStores<AppDbContext>()
			.AddDefaultTokenProviders();

		services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
		services.AddScoped<IJwtTokenService, JwtTokenService>();
		services.AddScoped<IAuthService, IdentityAuthService>();
		services.AddScoped<IUserService, IdentityUserService>();

		return services;
	}
}