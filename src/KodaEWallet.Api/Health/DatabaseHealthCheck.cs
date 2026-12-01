using System;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KodaEWallet.Api.Health;

public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            bool canConnect = await db.Database.CanConnectAsync(ct);
            return canConnect ? HealthCheckResult.Healthy("Database terkoneksi.")
                                : HealthCheckResult.Unhealthy("Database tidak dapat dijangkau.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Koneksi database gagal.", ex);
        }
    }
}
