using System;
using KodaEWallet.Application.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace KodaEWallet.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
	public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken ct) =>
		new Transaction(await db.Database.BeginTransactionAsync(ct));

	public async Task SaveChangesAsync(CancellationToken ct) => await db.SaveChangesAsync(ct);

	public void ClearTracking() => db.ChangeTracker.Clear();

	private sealed class Transaction(IDbContextTransaction transaction) : IUnitOfWorkTransaction
	{
		public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
		public ValueTask DisposeAsync() => transaction.DisposeAsync();
	}
}
