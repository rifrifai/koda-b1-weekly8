using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.Common;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Wallets;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Services;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace KodaEWallet.UnitTests.Application;

public class WalletServiceTests
{
    private readonly Mock<IWalletRepository> _wallets = new();
    private readonly Mock<ITransactionRepository> _transactions = new();
    private readonly Mock<IPaymentMethodRepository> _paymentMethods = new();
	private readonly Mock<IUserRepository> _users = new();
	private readonly Mock<IAuditRepository> _audits = new();
	private readonly Mock<IUnitOfWork> _uow = new();
	private readonly Mock<ICacheService> _cache = new();
	private readonly Mock<IPaymentGatewayClient> _gateway = new();

    public WalletServiceTests()
    {
        _uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<Result<TopUpConfirmResponse>>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<Result<TopUpConfirmResponse>>> op, CancellationToken ct) => op(ct));

        _uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<Result<TransferResponse>>>>(), It.IsAny<CancellationToken>()))
			.Returns((Func<CancellationToken, Task<Result<TransferResponse>>> op, CancellationToken ct) => op(ct));
    }

    private WalletService CreateSut() => new(
		_wallets.Object,
		_transactions.Object,
		_paymentMethods.Object,
		_users.Object,
		_audits.Object,
		_uow.Object,
		_cache.Object,
		_gateway.Object,
		NullLogger<WalletService>.Instance);

    [Fact]
    public async Task GetWalletAsync_WhenCacheHit_ShouldReturnCachedValueWithoutDatabaseCall()
    {
        // Arrange
        var expected = new WalletResponse
        {
            UserId = 1,
			OwnerName = "Nadia Putri",
			WalletNumber = "WAL001",
			Balance = 500_000m,
			Status = WalletStatus.Active
        };
        _cache.Setup(c => c.GetAsync<WalletResponse>(WalletService.WalletCacheKey(1), It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        
        var sut = CreateSut();
        // Act
        var result = await sut.GetWalletAsync(1, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(500_000m, result.Value.Balance);
        _wallets.Verify(w => w.GetInfoAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Fact]
	public async Task RequestTopUpAsync_WithValidInput_ShouldCreateTopUpAndAuditLog()
	{
		var wallet = Wallet.Create(1, "WAL001");
		var method = PaymentMethod.Create("QRIS", "QRIS", "Simulasi QRIS");

		_wallets.Setup(w => w.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(wallet);
		_paymentMethods.Setup(p => p.GetActiveByCodeAsync("QRIS", It.IsAny<CancellationToken>())).ReturnsAsync(method);

		var sut = CreateSut();

		var result = await sut.RequestTopUpAsync(1, new CreateTopUpRequest
		{
			Amount = 200_000m,
			PaymentMethodCode = "qris",
			Description = "Top up uji"
		}, CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Equal(200_000m, result.Value.Amount);
		Assert.Equal(TopUpStatus.Pending, result.Value.Status);
		_transactions.Verify(t => t.AddTopUp(It.IsAny<TopUpRequest>()), Times.Once);
		_audits.Verify(a => a.Add(It.IsAny<AuditLog>()), Times.Once);
		_uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task RequestTopUpAsync_WithZeroOrNegativeAmount_ShouldReturnValidationFailure()
	{
		var sut = CreateSut();

		var result = await sut.RequestTopUpAsync(1, new CreateTopUpRequest
		{
			Amount = 0m,
			PaymentMethodCode = "QRIS"
		}, CancellationToken.None);

		Assert.True(result.IsFailure);
		Assert.Equal(ErrorType.Validation, result.Error.Type);
	}

	[Fact]
	public async Task ConfirmTopUpAsync_WhenPendingAndSettled_ShouldCreditWalletAndInvalidateCache()
	{
		var wallet = Wallet.Create(1, "WAL001");
		wallet.Credit(100_000m);
		var method = PaymentMethod.Create("QRIS", "QRIS", "Simulasi QRIS");
		var tx = Transaction.CreateTopUp(wallet, 250_000m, "Top up");
		var topUp = TopUpRequest.Create(tx, wallet, method);

		_transactions.Setup(t => t.GetTopUpAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(topUp);
		_gateway.Setup(g => g.VerifyTopUpSettlementAsync(It.IsAny<string>(), 250_000m, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new GatewayVerificationResult(true, "GW-123", DateTime.UtcNow));

		var sut = CreateSut();

		var result = await sut.ConfirmTopUpAsync(1, 5, 0, CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Equal(100_000m, result.Value.BalanceBefore);
		Assert.Equal(350_000m, result.Value.BalanceAfter);
		Assert.Equal(350_000m, wallet.Balance);
		_cache.Verify(c => c.RemoveAsync(WalletService.WalletCacheKey(1), It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task ConfirmTopUpAsync_WhenAlreadyPaid_ShouldReturnConflictFailure()
	{
		var wallet = Wallet.Create(1, "WAL001");
		var method = PaymentMethod.Create("QRIS", "QRIS", "Simulasi QRIS");
		var tx = Transaction.CreateTopUp(wallet, 100_000m, "Top up");
		var topUp = TopUpRequest.Create(tx, wallet, method);
		topUp.MarkPaid();

		_transactions.Setup(t => t.GetTopUpAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(topUp);

		var sut = CreateSut();

		var result = await sut.ConfirmTopUpAsync(1, 5, 0, CancellationToken.None);

		Assert.True(result.IsFailure);
		Assert.Equal(ErrorType.Conflict, result.Error.Type);
	}

	[Fact]
	public async Task TransferAsync_WithSufficientBalance_ShouldMoveFundsRecordMutationsAndInvalidateBothCaches()
	{
		var sender = Wallet.Create(1, "WAL001");
		sender.Credit(500_000m);
		var receiver = Wallet.Create(2, "WAL002");
		receiver.Credit(100_000m);

		// Give distinct Id values via reflection since Id has private setter
		typeof(Wallet).GetProperty(nameof(Wallet.Id))!.SetValue(sender, 10L);
		typeof(Wallet).GetProperty(nameof(Wallet.Id))!.SetValue(receiver, 20L);

		_wallets.Setup(w => w.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(sender);
		_wallets.Setup(w => w.GetByNumberAsync("WAL002", It.IsAny<CancellationToken>())).ReturnsAsync(receiver);
		_users.Setup(u => u.GetFullNamesAsync(It.IsAny<IReadOnlyCollection<long>>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new Dictionary<long, string> { [1] = "Nadia Putri", [2] = "Bima Pratama" });

		var sut = CreateSut();

		var result = await sut.TransferAsync(1, new TransferRequest
		{
			ReceiverWalletNumber = "wal002",
			Amount = 150_000m,
			Description = "Makan siang"
		}, CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Equal(350_000m, sender.Balance);
		Assert.Equal(250_000m, receiver.Balance);
		_transactions.Verify(t => t.AddMutation(It.IsAny<WalletMutation>()), Times.Exactly(2));
		_cache.Verify(c => c.RemoveAsync(WalletService.WalletCacheKey(1), It.IsAny<CancellationToken>()), Times.Once);
		_cache.Verify(c => c.RemoveAsync(WalletService.WalletCacheKey(2), It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task TransferAsync_WhenInsufficientBalance_ShouldReturnUnprocessableAndWriteRejectedAudit()
	{
		var sender = Wallet.Create(1, "WAL001");
		sender.Credit(20_000m);
		var receiver = Wallet.Create(2, "WAL002");
		typeof(Wallet).GetProperty(nameof(Wallet.Id))!.SetValue(sender, 10L);
		typeof(Wallet).GetProperty(nameof(Wallet.Id))!.SetValue(receiver, 20L);

		_wallets.Setup(w => w.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(sender);
		_wallets.Setup(w => w.GetByNumberAsync("WAL002", It.IsAny<CancellationToken>())).ReturnsAsync(receiver);
		_users.Setup(u => u.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

		var sut = CreateSut();

		var result = await sut.TransferAsync(1, new TransferRequest
		{
			ReceiverWalletNumber = "WAL002",
			Amount = 100_000m
		}, CancellationToken.None);

		Assert.True(result.IsFailure);
		Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
		Assert.Equal(20_000m, sender.Balance);
		_audits.Verify(a => a.Add(It.Is<AuditLog>(log => log.Outcome == AuditOutcome.Rejected)), Times.Once);
	}

	[Fact]
	public async Task TransferAsync_ToOwnWallet_ShouldReturnValidationFailure()
	{
		var sender = Wallet.Create(1, "WAL001");
		sender.Credit(100_000m);
		typeof(Wallet).GetProperty(nameof(Wallet.Id))!.SetValue(sender, 10L);

		_wallets.Setup(w => w.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(sender);
		_wallets.Setup(w => w.GetByNumberAsync("WAL001", It.IsAny<CancellationToken>())).ReturnsAsync(sender);

		var sut = CreateSut();

		var result = await sut.TransferAsync(1, new TransferRequest
		{
			ReceiverWalletNumber = "WAL001",
			Amount = 50_000m
		}, CancellationToken.None);

		Assert.True(result.IsFailure);
		Assert.Equal(ErrorType.Validation, result.Error.Type);
	}
}
