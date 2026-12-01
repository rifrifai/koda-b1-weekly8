using System;

namespace KodaEWallet.Application.Repositories;

public interface IUnitOfWorkTransaction : IAsyncDisposable
{
	Task CommitAsync(CancellationToken ct);
}

public interface IUnitOfWork
{
	Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken ct);
	Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct);
	Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken ct);
	Task SaveChangesAsync(CancellationToken ct);
	void ClearTracking();
}
