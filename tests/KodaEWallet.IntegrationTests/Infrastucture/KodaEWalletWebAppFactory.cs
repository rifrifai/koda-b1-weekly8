using System;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KodaEWallet.IntegrationTests.Infrastucture;

public sealed class KodaEWalletWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
	public const string TestCustomerPassword = "Password123!";
	public const string TestAdminPassword = "AdminPassword123!";
	private static readonly string TestJwtKeyBase64 = Convert.ToBase64String(new byte[32]);

	private const string TestConnectionString =
		"Server=localhost,1433;Database=KodaEWalletWeekly8_Test;User Id=sa;Password=P@$$w0rd;TrustServerCertificate=True;";

	public async Task InitializeAsync()
	{
		// Pastikan database test bersih sebelum migrasi & seeding dijalankan
		var options = new DbContextOptionsBuilder<AppDbContext>()
			.UseSqlServer(TestConnectionString)
			.Options;

		await using var db = new AppDbContext(options);
		await db.Database.EnsureDeletedAsync();
	}

	public new async Task DisposeAsync()
	{
		await base.DisposeAsync();
	}

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Testing");

		builder.UseSetting("ConnectionStrings:Default", TestConnectionString);
		builder.UseSetting("Database:Provider", "SqlServer");
		builder.UseSetting("Redis:Enabled", "false");
		builder.UseSetting("Jwt:Issuer", "KodaWallet");
		builder.UseSetting("Jwt:Audience", "KodaWallet.Api");
		builder.UseSetting("Jwt:SigningKeyBase64", TestJwtKeyBase64);
		builder.UseSetting("Jwt:AccessTokenMinutes", "30");
		builder.UseSetting("Seed:AdminPassword", TestAdminPassword);
		builder.UseSetting("Seed:CustomerPassword", TestCustomerPassword);
	}
}
