using System;

namespace KodaEWallet.Infrastructure.Caching;

public sealed class RedisOptions
{
	public const string SectionName = "Redis";
	public bool Enabled { get; set; } = true;
	public string InstanceName { get; set; } = "kodawallet:";
	public bool EnableMemoryFallback { get; set; } = true;
}
