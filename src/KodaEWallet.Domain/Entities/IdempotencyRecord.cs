using System;

namespace KodaEWallet.Domain.Entities;

public sealed class IdempotencyRecord
{
    private IdempotencyRecord() { }

	public static IdempotencyRecord Create(
		long userId,
		string endpoint,
		string idempotencyKey,
		string requestHash,
		int responseStatusCode,
		string responseBody,
		TimeSpan ttl)
	{
		DateTime now = DateTime.UtcNow;
		return new()
		{
			UserId = userId,
			Endpoint = endpoint,
			IdempotencyKey = idempotencyKey,
			RequestHash = requestHash,
			ResponseStatusCode = responseStatusCode,
			ResponseBody = responseBody,
			CreatedAtUtc = now,
			ExpiresAtUtc = now.Add(ttl)
		};
	}

	public long Id { get; private set; }
	public long UserId { get; private set; }
	public string Endpoint { get; private set; } = "";
	public string IdempotencyKey { get; private set; } = "";
	public string RequestHash { get; private set; } = "";
	public int ResponseStatusCode { get; private set; }
	public string ResponseBody { get; private set; } = "";
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime ExpiresAtUtc { get; private set; }
}
