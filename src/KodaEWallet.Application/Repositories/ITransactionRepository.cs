using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Mutations;
using KodaEWallet.Application.DTOs.Transactions;
using KodaEWallet.Domain.Entities;

namespace KodaEWallet.Application.Repositories;

public interface ITransactionRepository
{
	void AddTransaction(Transaction transaction);
	void AddMutation(WalletMutation mutation);
	void AddTopUp(TopUpRequest topUp);
	Task<TopUpRequest?> GetTopUpAsync(long id, CancellationToken ct);

	Task<PagedResponse<TransactionResponse>> SearchTransactionsAsync(long walletId, HistoryQuery query, CancellationToken ct);
	Task<PagedResponse<MutationResponse>> SearchMutationsAsync(long walletId, HistoryQuery query, CancellationToken ct);
}

