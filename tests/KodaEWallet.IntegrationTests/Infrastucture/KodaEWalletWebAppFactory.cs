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

	private SqliteConnection? _connection;

	public Task InitializeAsync()
	{
		_connection = new SqliteConnection("DataSource=:memory:");
		return _connection.OpenAsync();
	}

	public new async Task DisposeAsync()
	{
		await base.DisposeAsync();
		if (_connection is not null)
		{
			await _connection.DisposeAsync();
		}
	}

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Testing");

		builder.ConfigureAppConfiguration((_, config) =>
		{
			config.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["Database:Provider"] = "Custom",
				["Redis:Enabled"] = "false",
				["Jwt:Issuer"] = "KodaWallet",
				["Jwt:Audience"] = "KodaWallet.Api",
				["Jwt:SigningKeyBase64"] = TestJwtKeyBase64,
				["Jwt:AccessTokenMinutes"] = "30",
				["Seed:AdminPassword"] = TestAdminPassword,
				["Seed:CustomerPassword"] = TestCustomerPassword
			});
		});

		builder.ConfigureServices(services =>
		{
			services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection!));
		});
	}
}
