using System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KodaEWallet.Application.Resilience;

public sealed class CircuitBreakerOpenException(
    string operationName,
    DateTime retryAfterUtc
) : Exception($"Circuit breaker untuk '{operationName}' sedang OPEN. Coba lagi setelah {retryAfterUtc:O}.")
{
    public string OperationName { get; } = operationName;
    public DateTime RetryAfterUtc { get; } = retryAfterUtc;
}

public sealed class ResiliencePolicy(IOptions<ResilienceOptions> options, ILogger<ResiliencePolicy> logger)
{
    private readonly ResilienceOptions _opt = options.Value;
	private readonly object _gate = new();
	private int _consecutiveFailures;
	private DateTime? _openedUntilUtc;

	public bool IsCircuitOpen
	{
		get
		{
			lock (_gate)
			{
				return _openedUntilUtc.HasValue && DateTime.UtcNow < _openedUntilUtc.Value;
			}
		}
	}

    public async Task<T> ExecuteAsync<T>(string operationName, Func<CancellationToken, Task<T>> action, CancellationToken ct)
	{
		EnsureCircuitClosed(operationName);

		Exception? lastException = null;
		int maxAttempts = Math.Max(1, _opt.MaxRetries + 1);

		for (int attempt = 1; attempt <= maxAttempts; attempt++)
		{
			ct.ThrowIfCancellationRequested();

			using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(Math.Max(50, _opt.TimeoutMs));

			try
			{
				T result = await action(timeoutCts.Token);
				RecordSuccess();
				return result;
			}
			catch (OperationCanceledException) when (!ct.IsCancellationRequested)
			{
				lastException = new TimeoutException($"Operasi '{operationName}' melebihi batas waktu {_opt.TimeoutMs}ms (attempt {attempt}/{maxAttempts}).");
				logger.LogWarning(lastException, "Timeout pada {OperationName} attempt {Attempt}/{MaxAttempts}", operationName, attempt, maxAttempts);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				lastException = ex;
				logger.LogWarning(ex, "Transient error pada {OperationName} attempt {Attempt}/{MaxAttempts}", operationName, attempt, maxAttempts);
			}

			if (attempt < maxAttempts)
			{
				int backoffMs = _opt.BaseDelayMs * (1 << (attempt - 1));
				await Task.Delay(backoffMs, ct);
			}
		}

		RecordFailure(operationName);
		throw lastException!;
	}

	private void EnsureCircuitClosed(string operationName)
	{
		lock (_gate)
		{
			if (_openedUntilUtc.HasValue)
			{
				if (DateTime.UtcNow < _openedUntilUtc.Value)
				{
					throw new CircuitBreakerOpenException(operationName, _openedUntilUtc.Value);
				}

				_openedUntilUtc = null;
				logger.LogInformation("Circuit breaker untuk {OperationName} berpindah ke HALF-OPEN", operationName);
			}
		}
	}

	private void RecordSuccess()
	{
		lock (_gate)
		{
			_consecutiveFailures = 0;
			_openedUntilUtc = null;
		}
	}

	private void RecordFailure(string operationName)
	{
		lock (_gate)
		{
			_consecutiveFailures++;
			if (_consecutiveFailures >= Math.Max(1, _opt.FailureThreshold))
			{
				_openedUntilUtc = DateTime.UtcNow.AddSeconds(Math.Max(5, _opt.BreakDurationSeconds));
				logger.LogError(
					"Circuit breaker OPEN untuk {OperationName} setelah {Failures} kegagalan berturut-turut. Dibuka kembali pada {RetryAfterUtc}",
					operationName, _consecutiveFailures, _openedUntilUtc);
			}
		}
	}
}
