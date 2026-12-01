using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Resilience;
using KodaEWallet.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace KodaEWallet.UnitTests.Application;

public class ResilienceAndCacheTests
{
    [Fact]
    public async Task ResiliencePolicy_WhenTransientFailureOccurs_ShouldRetryAndSucceed()
    {
        var policy = new ResiliencePolicy(
            Options.Create(new ResilienceOptions { MaxRetries = 2, BaseDelayMs = 10, TimeoutMs = 500, FailureThreshold = 3 }),
			NullLogger<ResiliencePolicy>.Instance
        );

        int attempts = 0;

        string result = await policy.ExecuteAsync("TestOp", _ =>
		{
			attempts++;
			if (attempts < 2)
				throw new InvalidOperationException("Temporary network blip");
			return Task.FromResult("OK");
		}, CancellationToken.None);

		Assert.Equal("OK", result);
		Assert.Equal(2, attempts);
		Assert.False(policy.IsCircuitOpen);
    }

    [Fact]
	public async Task ResiliencePolicy_WhenFailuresReachThreshold_ShouldOpenCircuitBreaker()
	{
		var policy = new ResiliencePolicy(
			Options.Create(new ResilienceOptions { MaxRetries = 0, BaseDelayMs = 5, TimeoutMs = 500, FailureThreshold = 2, BreakDurationSeconds = 30 }),
			NullLogger<ResiliencePolicy>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() =>
			policy.ExecuteAsync<string>("FailingOp", _ => throw new InvalidOperationException("Down"), CancellationToken.None));
		await Assert.ThrowsAsync<InvalidOperationException>(() =>
			policy.ExecuteAsync<string>("FailingOp", _ => throw new InvalidOperationException("Down"), CancellationToken.None));

		Assert.True(policy.IsCircuitOpen);
		await Assert.ThrowsAsync<CircuitBreakerOpenException>(() =>
			policy.ExecuteAsync("FailingOp", _ => Task.FromResult("ShouldNotRun"), CancellationToken.None));
	}

	[Fact]
	public async Task PaymentMethodService_ShouldUseCacheAside()
	{
		var repo = new Mock<IPaymentMethodRepository>();
		var cache = new Mock<ICacheService>();
		var expected = new List<PaymentMethodResponse>
		{
			new() { Id = 1, Code = "QRIS", Name = "QRIS", ProviderName = "Simulasi QRIS" }
		};

		cache.Setup(c => c.GetOrSetAsync(
				PaymentMethodService.ActiveCacheKey,
				It.IsAny<Func<CancellationToken, Task<List<PaymentMethodResponse>>>>(),
				It.IsAny<TimeSpan>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(expected);

		var sut = new PaymentMethodService(repo.Object, cache.Object, NullLogger<PaymentMethodService>.Instance);

		var result = await sut.GetActiveAsync(CancellationToken.None);

		Assert.Single(result);
		Assert.Equal("QRIS", result[0].Code);
		repo.Verify(r => r.GetActiveAsync(It.IsAny<CancellationToken>()), Times.Never);
	}
}
