using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Services;
using KodaEWallet.Infrastructure.Identity;
using KodaEWallet.Infrastructure.Persistence;
using KodaEWallet.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KodaEWallet.Infrastructure;

public static class DependencyInjection
{
	public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
	{
		string? connectionString = configuration.GetConnectionString("Default");
		if (string.IsNullOrWhiteSpace(connectionString))
		{
			throw new InvalidOperationException("ConnectionStrings:Default belum diisi (pakai user-secrets)");
		}
		
		services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

		services.AddScoped<IUnitOfWork, UnitOfWork>();
		services.AddScoped<IWalletRepository, WalletRepository>();
		services.AddScoped<ITransactionRepository, TransactionRepository>();
		services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
		services.AddScoped<IAuditRepository, AuditRepository>();
		services.AddScoped<IUserRepository, UserRepository>();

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