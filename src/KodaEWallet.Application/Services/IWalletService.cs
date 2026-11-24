using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Mutations;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Transactions;
using KodaEWallet.Application.DTOs.Wallets;

namespace KodaEWallet.Application.Services;

public interface IWalletService
{
	Task<WalletResponse> GetWalletAsync(long userId, CancellationToken ct);
	Task<TopUpResponse> RequestTopUpAsync(long userId, CreateTopUpRequest request, CancellationToken ct);
	Task<TopUpConfirmResponse> ConfirmTopUpAsync(long userId, long topUpRequestId, int delayMs, CancellationToken ct);
	Task<TransferResponse> TransferAsync(long senderUserId, TransferRequest request, CancellationToken ct);
	Task<PagedResponse<TransactionResponse>> GetTransactionsAsync(long userId, HistoryQuery query, CancellationToken ct);
	Task<RecipientResponse> FindRecipientAsync(string query, CancellationToken ct);
	Task<PagedResponse<MutationResponse>> GetMutationsAsync(long userId, HistoryQuery query, CancellationToken ct);
}