using System;

namespace KodaEWallet.Application.Abstractions;

public sealed record IdempotencyEntry(
	long UserId,
	string Endpoint,
	string IdempotencyKey,
	string RequestHash,
	int ResponseStatusCode,
	string ResponseBody
);

public interface IIdempotencyStore
{
	Task<IdempotencyEntry?> GetAsync(long userId, string endpoint, string idempotencyKey, CancellationToken ct);
	Task SaveAsync(IdempotencyEntry entry, TimeSpan ttl, CancellationToken ct);
}
