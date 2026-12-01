using System;
using System.Text.Json;
using KodaEWallet.Application.Abstractions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace KodaEWallet.Infrastructure.Caching;

public sealed class RedisCacheService(
	IConnectionMultiplexer? redis,
	IMemoryCache memoryCache,
	IOptions<RedisOptions> options,
	ILogger<RedisCacheService> logger) : ICacheService
{
	private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
	private readonly RedisOptions _options = options.Value;

	private string PrefixKey(string key) => $"{_options.InstanceName}{key}";

	private bool CanUseRedis => _options.Enabled && redis is not null && redis.IsConnected;

	public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
	{
		string fullKey = PrefixKey(key);

		if (CanUseRedis)
		{
			try
			{
				IDatabase db = redis!.GetDatabase();
				RedisValue raw = await db.StringGetAsync(fullKey);
				if (raw.HasValue)
				{
					return JsonSerializer.Deserialize<T>(raw.ToString(), SerializerOptions);
				}
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Redis GET gagal untuk key {CacheKey}; mencoba fallback", fullKey);
			}
		}

		if (_options.EnableMemoryFallback && memoryCache.TryGetValue(fullKey, out T? fallbackValue))
		{
			return fallbackValue;
		}

		return default;
	}

	public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
	{
		string fullKey = PrefixKey(key);

		if (_options.EnableMemoryFallback)
		{
			memoryCache.Set(fullKey, value, ttl);
		}

		if (CanUseRedis)
		{
			try
			{
				IDatabase db = redis!.GetDatabase();
				string json = JsonSerializer.Serialize(value, SerializerOptions);
				await db.StringSetAsync(fullKey, json, ttl);
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Redis SET gagal untuk key {CacheKey}; fallback in-memory tetap aktif", fullKey);
			}
		}
	}

	public async Task RemoveAsync(string key, CancellationToken ct = default)
	{
		string fullKey = PrefixKey(key);

		if (_options.EnableMemoryFallback)
		{
			memoryCache.Remove(fullKey);
		}

		if (CanUseRedis)
		{
			try
			{
				IDatabase db = redis!.GetDatabase();
				await db.KeyDeleteAsync(fullKey);
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Redis DEL gagal untuk key {CacheKey}", fullKey);
			}
		}
	}

	public async Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, CancellationToken ct = default)
	{
		T? existing = await GetAsync<T>(key, ct);
		if (existing is not null)
		{
			return existing;
		}

		T created = await factory(ct);
		if (created is not null)
		{
			await SetAsync(key, created, ttl, ct);
		}

		return created;
	}
}