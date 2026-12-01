using System;
using KodaEWallet.Infrastructure.Caching;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace KodaEWallet.Api.Health;

public sealed class RedisHealthCheck(
    IConnectionMultiplexer? redis,
    IOptions<RedisOptions> options
) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
	{
		if (!options.Value.Enabled || redis is null)
		{
			return HealthCheckResult.Healthy("Redis dinonaktifkan; in-memory fallback aktif.");
		}

		try
		{
			if (!redis.IsConnected)
			{
				return HealthCheckResult.Degraded("Redis tidak terhubung; aplikasi menggunakan in-memory fallback.");
			}

			TimeSpan latency = await redis.GetDatabase().PingAsync();
			return HealthCheckResult.Healthy($"Redis terkoneksi (ping {latency.TotalMilliseconds:F1}ms).");
		}
		catch (Exception ex)
		{
			return HealthCheckResult.Degraded("Redis ping gagal; aplikasi menggunakan in-memory fallback.", ex);
		}
	}
}
