using System;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.Common;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Mutations;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Transactions;
using KodaEWallet.Application.DTOs.Wallets;
using KodaEWallet.Application.Exceptions;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace KodaEWallet.Application.Services;

public class WalletService(
	IWalletRepository wallets, 
	ITransactionRepository transactions, 
	IPaymentMethodRepository paymentMethods, 
	IUserRepository users, 
	IAuditRepository audits, 
	IUnitOfWork uow,
	ICacheService cache,
	IPaymentGatewayClient paymentGateway,
	ILogger<WalletService> logger) : IWalletService
{
	private static readonly TimeSpan WalletCacheTtl = TimeSpan.FromMinutes(2);
	public static string WalletCacheKey(long userId) => $"wallet:user:{userId}";

	public async Task<Result<WalletResponse>> GetWalletAsync(long userId, CancellationToken ct)
	{
		string key = WalletCacheKey(userId);
		WalletResponse? cached = await cache.GetAsync<WalletResponse>(key, ct);
		if (cached is not null)
		{
			logger.LogDebug("Cache hit untuk wallet user {UserId}", userId);
			return cached;
		}

		WalletResponse? info = await wallets.GetInfoAsync(userId, ct);
		if (info is null)
		{
			logger.LogWarning("Wallet untuk user {UserId} tidak ditemukan", userId);
			return Error.NotFound($"Wallet untuk user dengan id {userId} tidak ditemukan");
		}

		await cache.SetAsync(key, info, WalletCacheTtl, ct);
		return info;
	}

	public async Task<Result<TopUpResponse>> RequestTopUpAsync(long userId, CreateTopUpRequest request, CancellationToken ct)
	{
		Error? amountError = ValidateAmount(request.Amount);
		if (amountError is not null)
			return amountError;

		Wallet? wallet = await wallets.GetByUserIdAsync(userId, ct);
		if (wallet is null)
			return Error.NotFound($"Wallet untuk user dengan id {userId} tidak ditemukan");

		Error? activeError = EnsureActive(wallet, "tujuan");
		if (activeError is not null)
			return activeError;

		string code = request.PaymentMethodCode.Trim().ToUpperInvariant();
		PaymentMethod? method = await paymentMethods.GetActiveByCodeAsync(code, ct);
		if (method is null)
			return Error.NotFound($"Metode pembayaran {code} tidak ditemukan atau tidak aktif");

		var transaction = Transaction.CreateTopUp(wallet, request.Amount, DefaultIfEmpty(request.Description, "Top up saldo"));
		var topUp = TopUpRequest.Create(transaction, wallet, method);

		transactions.AddTransaction(transaction);
		transactions.AddTopUp(topUp);
		audits.Add(AuditLog.Create(AuditAction.TopUpRequested, transaction.ReferenceNo,
			AuditOutcome.Success, "Permintaan top up dibuat", userId, transaction));

		await uow.SaveChangesAsync(ct);

		logger.LogInformation(
			"Permintaan top up dibuat: ReferenceNo={ReferenceNo}, UserId={UserId}, Method={MethodCode}, Amount={Amount}",
			transaction.ReferenceNo, userId, code, request.Amount);

		return new TopUpResponse
		{
			TopUpRequestId = topUp.Id,
			ReferenceNo = transaction.ReferenceNo,
			WalletNumber = wallet.WalletNumber,
			PaymentMethod = method.Name,
			Amount = topUp.Amount,
			Status = topUp.Status,
			ProviderReference = topUp.ProviderReference,
			ExpiresAtUtc = topUp.ExpiresAtUtc
		};
	}

	public async Task<Result<TopUpConfirmResponse>> ConfirmTopUpAsync(long userId, long topUpRequestId, int delayMs, CancellationToken ct)
	{
		Result<TopUpConfirmResponse> result = await uow.ExecuteInTransactionAsync(async token =>
		{
			TopUpRequest? topUp = await transactions.GetTopUpAsync(topUpRequestId, token);
			if (topUp is null || topUp.Wallet.UserId != userId)
				return Result.Failure<TopUpConfirmResponse>(Error.NotFound($"Top up dengan id {topUpRequestId} tidak ditemukan"));

			if (topUp.Status != TopUpStatus.Pending)
				return Result.Failure<TopUpConfirmResponse>(Error.Conflict($"Top up sudah diproses (status {topUp.Status})"));

			if (topUp.ExpiresAtUtc < DateTime.UtcNow)
				return Result.Failure<TopUpConfirmResponse>(Error.Validation("Batas waktu pembayaran top up sudah lewat"));

			Wallet wallet = topUp.Wallet;
			Transaction transaction = topUp.Transaction;
			Error? activeError = EnsureActive(wallet, "tujuan");
			if (activeError is not null)
				return Result.Failure<TopUpConfirmResponse>(activeError);

			if (delayMs > 0)
			{
				await Task.Delay(delayMs, token);
			}

			GatewayVerificationResult verification = await paymentGateway.VerifyTopUpSettlementAsync(
				topUp.ProviderReference ?? transaction.ReferenceNo, topUp.Amount, token);

			if (!verification.IsSettled)
			{
				return Result.Failure<TopUpConfirmResponse>(
					Error.Unprocessable("Pembayaran belum terverifikasi oleh provider pembayaran"));
			}

			decimal balanceBefore = wallet.Balance;
			wallet.Credit(topUp.Amount);
			topUp.MarkPaid();
			transaction.MarkSuccess();
			transactions.AddMutation(WalletMutation.Create(
				transaction, wallet, MutationDirection.In, topUp.Amount, balanceBefore, wallet.Balance));

			audits.Add(AuditLog.Create(AuditAction.TopUpPaid, transaction.ReferenceNo,
				AuditOutcome.Success, "Pembayaran top up dikonfirmasi", wallet.UserId, transaction));

			await uow.SaveChangesAsync(token);

			return Result.Success(new TopUpConfirmResponse
			{
				ReferenceNo = transaction.ReferenceNo,
				Status = topUp.Status,
				Amount = topUp.Amount,
				BalanceBefore = balanceBefore,
				BalanceAfter = wallet.Balance,
				PaidAtUtc = topUp.PaidAtUtc
			});
		}, ct);

		if (result.IsSuccess)
		{
			await cache.RemoveAsync(WalletCacheKey(userId), ct);
			logger.LogInformation(
				"Top up dikonfirmasi: ReferenceNo={ReferenceNo}, UserId={UserId}, Amount={Amount}, BalanceAfter={BalanceAfter}",
				result.Value.ReferenceNo, userId, result.Value.Amount, result.Value.BalanceAfter);
		}
		else
		{
			logger.LogWarning(
				"Konfirmasi top up ditolak: TopUpRequestId={TopUpRequestId}, UserId={UserId}, Reason={Reason}",
				topUpRequestId, userId, result.Error.Message);
		}

		return result;
	}

	public async Task<Result<TransferResponse>> TransferAsync(long senderUserId, TransferRequest request, CancellationToken ct)
	{
		Error? amountError = ValidateAmount(request.Amount);
		if (amountError is not null)
		{
			await LogRejectedTransferAsync(senderUserId, amountError.Message, ct);
			return amountError;
		}

		long? receiverUserIdToInvalidate = null;

		Result<TransferResponse> result = await uow.ExecuteInTransactionAsync(async token =>
		{
			Wallet? sender = await wallets.GetByUserIdAsync(senderUserId, token);
			if (sender is null)
				return Result.Failure<TransferResponse>(Error.NotFound($"Wallet untuk user dengan id {senderUserId} tidak ditemukan"));

			string receiverNumber = request.ReceiverWalletNumber.Trim().ToUpperInvariant();
			Wallet? receiver = await wallets.GetByNumberAsync(receiverNumber, token);
			if (receiver is null)
				return Result.Failure<TransferResponse>(Error.NotFound($"Wallet dengan nomor {receiverNumber} tidak ditemukan"));

			if (receiver.Id == sender.Id)
				return Result.Failure<TransferResponse>(Error.Validation("Tidak bisa transfer ke wallet sendiri"));

			Error? senderActiveErr = EnsureActive(sender, "pengirim");
			if (senderActiveErr is not null)
				return Result.Failure<TransferResponse>(senderActiveErr);

			Error? receiverActiveErr = EnsureActive(receiver, "penerima");
			if (receiverActiveErr is not null)
				return Result.Failure<TransferResponse>(receiverActiveErr);

			if (sender.Balance < request.Amount)
				return Result.Failure<TransferResponse>(Error.Unprocessable("Saldo tidak mencukupi"));

			decimal senderBefore = sender.Balance;
			decimal receiverBefore = receiver.Balance;

			sender.Debit(request.Amount);
			receiver.Credit(request.Amount);

			var transaction = Transaction.CreateTransfer(sender, receiver, request.Amount,
				DefaultIfEmpty(request.Description, "Transfer saldo"));

			transactions.AddTransaction(transaction);
			transactions.AddMutation(WalletMutation.Create(
				transaction, sender, MutationDirection.Out, request.Amount, senderBefore, sender.Balance));
			transactions.AddMutation(WalletMutation.Create(
				transaction, receiver, MutationDirection.In, request.Amount, receiverBefore, receiver.Balance));
			audits.Add(AuditLog.Create(AuditAction.TransferCreated, transaction.ReferenceNo,
				AuditOutcome.Success, "Transfer berhasil", sender.UserId, transaction));

			await uow.SaveChangesAsync(token);

			receiverUserIdToInvalidate = receiver.UserId;
			Dictionary<long, string> names = await users.GetFullNamesAsync([sender.UserId, receiver.UserId], token);

			return Result.Success(new TransferResponse
			{
				ReferenceNo = transaction.ReferenceNo,
				Status = transaction.Status,
				SenderName = names.GetValueOrDefault(sender.UserId, string.Empty),
				SenderWalletNumber = sender.WalletNumber,
				ReceiverName = names.GetValueOrDefault(receiver.UserId, string.Empty),
				ReceiverWalletNumber = receiver.WalletNumber,
				Amount = request.Amount,
				SenderBalanceBefore = senderBefore,
				SenderBalanceAfter = sender.Balance
			});
		}, ct);

		if (result.IsFailure)
		{
			await LogRejectedTransferAsync(senderUserId, result.Error.Message, ct);
			logger.LogWarning(
				"Transfer ditolak: SenderUserId={SenderUserId}, Receiver={ReceiverWallet}, Amount={Amount}, Reason={Reason}",
				senderUserId, request.ReceiverWalletNumber, request.Amount, result.Error.Message);
			return result;
		}

		await cache.RemoveAsync(WalletCacheKey(senderUserId), ct);
		if (receiverUserIdToInvalidate.HasValue)
		{
			await cache.RemoveAsync(WalletCacheKey(receiverUserIdToInvalidate.Value), ct);
		}

		logger.LogInformation(
			"Transfer berhasil: ReferenceNo={ReferenceNo}, Sender={SenderWallet}, Receiver={ReceiverWallet}, Amount={Amount}",
			result.Value.ReferenceNo, result.Value.SenderWalletNumber, result.Value.ReceiverWalletNumber, result.Value.Amount);

		return result;
	}

	private async Task LogRejectedTransferAsync(long senderUserId, string reason, CancellationToken ct)
	{
		uow.ClearTracking();

		long? actor = await users.ExistsAsync(senderUserId, ct) ? senderUserId : null;

		audits.Add(AuditLog.Create(AuditAction.TransferRejected, null,
			AuditOutcome.Rejected, $"Transfer ditolak: {reason}", actor, null));
		await uow.SaveChangesAsync(ct);
	}

	public async Task<Result<PagedResponse<TransactionResponse>>> GetTransactionsAsync(long userId, HistoryQuery query, CancellationToken ct)
	{
		long? walletId = await wallets.GetIdByUserIdAsync(userId, ct);
		if (walletId is null)
			return Error.NotFound($"Wallet untuk user dengan id {userId} tidak ditemukan");

		return await transactions.SearchTransactionsAsync(walletId.Value, query, ct);
	}

	public async Task<Result<PagedResponse<MutationResponse>>> GetMutationsAsync(long userId, HistoryQuery query, CancellationToken ct)
	{
		long? walletId = await wallets.GetIdByUserIdAsync(userId, ct);
		if (walletId is null)
			return Error.NotFound($"Wallet untuk user dengan id {userId} tidak ditemukan");

		return await transactions.SearchMutationsAsync(walletId.Value, query, ct);
	}

	public async Task<Result<RecipientResponse>> FindRecipientAsync(string query, CancellationToken ct)
	{
		RecipientResponse? recipient = await wallets.GetRecipientAsync(query.Trim(), ct);
		if (recipient is null)
			return Error.NotFound("Penerima tidak ditemukan");

		return recipient;
	}

	private static Error? EnsureActive(Wallet wallet, string role) =>
		wallet.IsActive ? null : Error.Validation($"Wallet {role} tidak aktif (status {wallet.Status})");

	private static Error? ValidateAmount(decimal amount)
	{
		if (amount <= 0)
			return Error.Validation("Nominal harus lebih dari 0");

		if (decimal.Round(amount, 2) != amount)
			return Error.Validation("Nominal maksimal 2 angka di belakang koma");

		return null;
	}

	private static string DefaultIfEmpty(string? text, string fallback) => string.IsNullOrWhiteSpace(text) ? fallback : text.Trim();
}
