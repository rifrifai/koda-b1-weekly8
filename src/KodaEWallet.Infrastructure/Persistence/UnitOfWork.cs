using System;
using KodaEWallet.Application.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KodaEWallet.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
	public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken ct) =>
		new Transaction(await db.Database.BeginTransactionAsync(ct));

	public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
	{
		IExecutionStrategy strategy = db.Database.CreateExecutionStrategy();
		return await strategy.ExecuteAsync(async () =>
		{
			await using IDbContextTransaction tx = await db.Database.BeginTransactionAsync(ct);
			try
			{
				T result = await operation(ct);
				await tx.CommitAsync(ct);
				return result;
			}
			catch
			{
				await tx.RollbackAsync(ct);
				throw;
			}
		});
	}

	public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken ct)
	{
		await ExecuteInTransactionAsync<object?>(async token =>
		{
			await operation(token);
			return null;
		}, ct);
	}

	public async Task SaveChangesAsync(CancellationToken ct) => await db.SaveChangesAsync(ct);

	public void ClearTracking() => db.ChangeTracker.Clear();

	private sealed class Transaction(IDbContextTransaction transaction) : IUnitOfWorkTransaction
	{
		public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
		public ValueTask DisposeAsync() => transaction.DisposeAsync();
	}
}
