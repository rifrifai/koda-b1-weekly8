using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Mutations;
using KodaEWallet.Application.DTOs.Transactions;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Repositories;

public sealed class TransactionRepository(AppDbContext db) : ITransactionRepository
{
	public void AddMutation(WalletMutation mutation) => db.WalletMutations.Add(mutation);

	public void AddTopUp(TopUpRequest topUp) => db.TopUpRequests.Add(topUp);

	public void AddTransaction(Transaction transaction) => db.Transactions.Add(transaction);

	public Task<TopUpRequest?> GetTopUpAsync(long id, CancellationToken ct) =>
		db.TopUpRequests
			.Include(t => t.Transaction)
			.Include(t => t.Wallet)
			.FirstOrDefaultAsync(t => t.Id == id, ct);

	public async Task<PagedResponse<MutationResponse>> SearchMutationsAsync(long walletId, HistoryQuery query, CancellationToken ct)
	{
		IQueryable<WalletMutation> q = db.WalletMutations.AsNoTracking()
			.Where(m => m.WalletId == walletId);

		if (!string.IsNullOrWhiteSpace(query.Search))
		{
			string search = query.Search.Trim();
			q = q.Where(m => m.Transaction.ReferenceNo.Contains(search));
		}
		if (query.Type != null)
		{
			string type = query.Type;
			q = q.Where(m => m.Transaction.Type == type);
		}
		if (query.Status != null)
		{
			string status = query.Status;
			q = q.Where(m => m.Transaction.Status == status);
		}
		if (query.Direction != null)
		{
			string direction = query.Direction;
			q = q.Where(m => m.Direction == direction);
		}
		if (query.DateFrom != null)
		{
			DateTime from = query.DateFrom.Value.Date;
			q = q.Where(m => m.CreatedAtUtc >= from);
		}
		if (query.DateTo != null)
		{
			DateTime toExclusive = query.DateTo.Value.Date.AddDays(1);
			q = q.Where(m => m.CreatedAtUtc < toExclusive);
		}

		bool desc = query.SortDir != "asc";
		q = (query.SortBy, desc) switch
		{
			("amount", true) => q.OrderByDescending(m => m.Amount).ThenByDescending(m => m.Id),
			("amount", false) => q.OrderBy(m => m.Amount).ThenBy(m => m.Id),
			(_, true) => q.OrderByDescending(m => m.CreatedAtUtc).ThenByDescending(m => m.Id),
			_ => q.OrderBy(m => m.CreatedAtUtc).ThenBy(m => m.Id)
		};

		int total = await q.CountAsync(ct);

		List<MutationResponse> items = await q
			.Skip((query.Page - 1) * query.PageSize)
			.Take(query.PageSize)
			.Select(m => new MutationResponse
			{
				Id = m.Id,
				ReferenceNo = m.Transaction.ReferenceNo,
				TransactionType = m.Transaction.Type,
				Direction = m.Direction,
				Amount = m.Amount,
				BalanceBefore = m.BalanceBefore,
				BalanceAfter = m.BalanceAfter,
				CreatedAtUtc = m.CreatedAtUtc
			})
			.ToListAsync(ct);

		return new PagedResponse<MutationResponse>
		{
			Page = query.Page,
			PageSize = query.PageSize,
			TotalCount = total,
			Items = items
		};
	}

	public async Task<PagedResponse<TransactionResponse>> SearchTransactionsAsync(long walletId, HistoryQuery query, CancellationToken ct)
	{
		IQueryable<Transaction> q = db.Transactions.AsNoTracking()
			.Where(t => t.SenderWalletId == walletId || t.ReceiverWalletId == walletId);

		if (!string.IsNullOrWhiteSpace(query.Search))
		{
			string search = query.Search.Trim();
			q = q.Where(t => t.ReferenceNo.Contains(search));
		}
		if (query.Type != null)
		{
			string type = query.Type;
			q = q.Where(t => t.Type == type);
		}
		if (query.Status != null)
		{
			string status = query.Status;
			q = q.Where(t => t.Status == status);
		}
		if (query.Direction == MutationDirection.In)
		{
			q = q.Where(t => t.ReceiverWalletId == walletId);
		}
		else if (query.Direction == MutationDirection.Out)
		{
			q = q.Where(t => t.SenderWalletId == walletId);
		}
		if (query.DateFrom != null)
		{
			DateTime from = query.DateFrom.Value.Date;
			q = q.Where(t => t.CreatedAtUtc >= from);
		}
		if (query.DateTo != null)
		{
			DateTime toExclusive = query.DateTo.Value.Date.AddDays(1);
			q = q.Where(t => t.CreatedAtUtc < toExclusive);
		}

		bool desc = query.SortDir != "asc";
		q = (query.SortBy, desc) switch
		{
			("amount", true) => q.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Id),
			("amount", false) => q.OrderBy(t => t.Amount).ThenBy(t => t.Id),
			(_, true) => q.OrderByDescending(t => t.CreatedAtUtc).ThenByDescending(t => t.Id),
			_ => q.OrderBy(t => t.CreatedAtUtc).ThenBy(t => t.Id)
		};

		int total = await q.CountAsync(ct);

		var rows = await q
			.Skip((query.Page - 1) * query.PageSize)
			.Take(query.PageSize)
			.Select(t => new
			{
				t.Id,
				t.ReferenceNo,
				t.Type,
				Direction = t.ReceiverWalletId == walletId ? MutationDirection.In : MutationDirection.Out,
				t.Amount,
				t.Status,
				t.Description,
				SenderWalletNumber = t.SenderWallet == null ? null : t.SenderWallet.WalletNumber,
				ReceiverWalletNumber = t.ReceiverWallet.WalletNumber,
				CounterpartyUserId = t.ReceiverWalletId == walletId
					? (t.SenderWallet == null ? (long?)null : t.SenderWallet.UserId)
					: (long?)t.ReceiverWallet.UserId,
				t.CreatedAtUtc,
				t.CompletedAtUtc
			})
			.ToListAsync(ct);

		long[] userIds = rows.Where(r => r.CounterpartyUserId != null).Select(r => r.CounterpartyUserId!.Value).Distinct().ToArray();
		Dictionary<long, string> names = await db.Users.AsNoTracking()
			.Where(u => userIds.Contains(u.Id))
			.ToDictionaryAsync(u => u.Id, u => u.FullName, ct);

		List<TransactionResponse> items = rows.Select(r => new TransactionResponse
		{
			Id = r.Id,
			ReferenceNo = r.ReferenceNo,
			Type = r.Type,
			Direction = r.Direction,
			Amount = r.Amount,
			Status = r.Status,
			Description = r.Description,
			SenderWalletNumber = r.SenderWalletNumber,
			CounterpartyName = r.CounterpartyUserId is long id && names.TryGetValue(id, out string? name) ? name : null,
			ReceiverWalletNumber = r.ReceiverWalletNumber,
			CreatedAtUtc = r.CreatedAtUtc,
			CompletedAtUtc = r.CompletedAtUtc
		}).ToList();

		return new PagedResponse<TransactionResponse>
		{
			Page = query.Page,
			PageSize = query.PageSize,
			TotalCount = total,
			Items = items
		};
	}
}
