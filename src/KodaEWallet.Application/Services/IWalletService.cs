using System;
using KodaEWallet.Application.Common;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Mutations;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Transactions;
using KodaEWallet.Application.DTOs.Wallets;

namespace KodaEWallet.Application.Services;

public interface IWalletService
{
	Task<Result<WalletResponse>> GetWalletAsync(long userId, CancellationToken ct);
	Task<Result<TopUpResponse>> RequestTopUpAsync(long userId, CreateTopUpRequest request, CancellationToken ct);
	Task<Result<TopUpConfirmResponse>> ConfirmTopUpAsync(long userId, long topUpRequestId, int delayMs, CancellationToken ct);
	Task<Result<TransferResponse>> TransferAsync(long senderUserId, TransferRequest request, CancellationToken ct);
	Task<Result<PagedResponse<TransactionResponse>>> GetTransactionsAsync(long userId, HistoryQuery query, CancellationToken ct);
	Task<Result<RecipientResponse>> FindRecipientAsync(string query, CancellationToken ct);
	Task<Result<PagedResponse<MutationResponse>>> GetMutationsAsync(long userId, HistoryQuery query, CancellationToken ct);
}