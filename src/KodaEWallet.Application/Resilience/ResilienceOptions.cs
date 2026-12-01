using System;

namespace KodaEWallet.Application.Resilience;

public sealed class ResilienceOptions
{
	public const string SectionName = "Resilience";
	public int TimeoutMs { get; set; } = 3000;
	public int MaxRetries { get; set; } = 2;
	public int BaseDelayMs { get; set; } = 150;
	public int FailureThreshold { get; set; } = 3;
	public int BreakDurationSeconds { get; set; } = 30;
}
