using System;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Repositories;

public sealed class IdempotencyStore(AppDbContext db) : IIdempotencyStore
{
	public async Task<IdempotencyEntry?> GetAsync(long userId, string endpoint, string idempotencyKey, CancellationToken ct)
	{
		DateTime now = DateTime.UtcNow;
		return await db.IdempotencyRecords.AsNoTracking()
			.Where(x => x.UserId == userId
				&& x.Endpoint == endpoint
				&& x.IdempotencyKey == idempotencyKey
				&& x.ExpiresAtUtc > now)
			.Select(x => new IdempotencyEntry(
				x.UserId,
				x.Endpoint,
				x.IdempotencyKey,
				x.RequestHash,
				x.ResponseStatusCode,
				x.ResponseBody))
			.FirstOrDefaultAsync(ct);
	}

	public async Task SaveAsync(IdempotencyEntry entry, TimeSpan ttl, CancellationToken ct)
	{
		bool exists = await db.IdempotencyRecords.AnyAsync(
			x => x.UserId == entry.UserId && x.Endpoint == entry.Endpoint && x.IdempotencyKey == entry.IdempotencyKey, ct);
		if (exists)
			return;

		var record = IdempotencyRecord.Create(
			entry.UserId,
			entry.Endpoint,
			entry.IdempotencyKey,
			entry.RequestHash,
			entry.ResponseStatusCode,
			entry.ResponseBody,
			ttl);

		db.IdempotencyRecords.Add(record);
		try
		{
			await db.SaveChangesAsync(ct);
		}
		catch (DbUpdateException)
		{
			db.ChangeTracker.Clear();
		}
	}
}