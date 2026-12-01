using System;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Domain.Exceptions;

namespace KodaEWallet.UnitTests.Domain;

public class WalletDomainTests
{
    [Fact]
    public void Create_ShouldInitializeActiveWalletWithZeroBalance()
	{
		var wallet = Wallet.Create(10, "WAL010");

		Assert.Equal(10, wallet.UserId);
		Assert.Equal("WAL010", wallet.WalletNumber);
		Assert.Equal(0m, wallet.Balance);
		Assert.Equal(WalletStatus.Active, wallet.Status);
		Assert.True(wallet.IsActive);
	}

	[Fact]
	public void CreditAndDebit_ShouldUpdateBalanceAccurately()
	{
		var wallet = Wallet.Create(1, "WAL001");

		wallet.Credit(250_000m);
		wallet.Debit(75_000m);

		Assert.Equal(175_000m, wallet.Balance);
		Assert.NotNull(wallet.UpdatedAtUtc);
	}

	[Fact]
	public void Debit_WhenAmountExceedsBalance_ShouldThrowInsufficientBalanceException()
	{
		var wallet = Wallet.Create(1, "WAL001");
		wallet.Credit(50_000m);

		Assert.Throws<InsufficientBalanceException>(() => wallet.Debit(100_000m));
		Assert.Equal(50_000m, wallet.Balance);
	}

	[Fact]
	public void TopUpRequest_MarkPaid_ShouldTransitionFromPendingToPaid()
	{
		var wallet = Wallet.Create(1, "WAL001");
		var method = PaymentMethod.Create("QRIS", "QRIS", "Simulasi QRIS");
		var tx = Transaction.CreateTopUp(wallet, 100_000m, "Top up");
		var topUp = TopUpRequest.Create(tx, wallet, method);

		topUp.MarkPaid();
		tx.MarkSuccess();

		Assert.Equal(TopUpStatus.Paid, topUp.Status);
		Assert.NotNull(topUp.PaidAtUtc);
		Assert.Equal(TransactionStatus.Success, tx.Status);
		Assert.NotNull(tx.CompletedAtUtc);
	}
}
