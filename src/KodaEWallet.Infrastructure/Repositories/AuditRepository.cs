using System;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.AuditLogs;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Repositories;

public sealed class AuditRepository(AppDbContext db, ICorrelationContext correlation) : IAuditRepository
{
	public void Add(AuditLog log)
	{
		if (!string.IsNullOrWhiteSpace(correlation.CorrelationId))
		{
			log.SetCorrelationId(correlation.CorrelationId);
		}
		db.AuditLogs.Add(log);
	}

	public async Task<PagedResponse<AuditLogResponse>> GetPageAsync(int page, int pageSize, CancellationToken ct)
	{
		int total = await db.AuditLogs.CountAsync(ct);

		var rows = await db.AuditLogs.AsNoTracking()
			.OrderByDescending(a => a.CreatedAtUtc)
			.ThenByDescending(a => a.Id)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.Select(a => new
			{
				a.Id,
				a.ActorUserId,
				a.Action,
				a.EntityType,
				a.EntityId,
				a.Outcome,
				a.Description,
				a.CorrelationId,
				a.CreatedAtUtc
			})
			.ToListAsync(ct);

		long[] actorIds = rows.Where(r => r.ActorUserId != null).Select(r => r.ActorUserId!.Value).Distinct().ToArray();
		Dictionary<long, string?> emails = await db.Users.AsNoTracking()
			.Where(u => actorIds.Contains(u.Id))
			.ToDictionaryAsync(u => u.Id, u => u.Email, ct);

		List<AuditLogResponse> items = rows.Select(r => new AuditLogResponse
		{
			Id = r.Id,
			ActorEmail = r.ActorUserId is long id && emails.TryGetValue(id, out string? email) ? email : null,
			Action = r.Action,
			EntityType = r.EntityType,
			EntityId = r.EntityId,
			Outcome = r.Outcome,
			Description = r.Description,
			CorrelationId = r.CorrelationId,
			CreatedAtUtc = r.CreatedAtUtc
		}).ToList();

		return new PagedResponse<AuditLogResponse>
		{
			Page = page,
			PageSize = pageSize,
			TotalCount = total,
			Items = items
		};
	}
}