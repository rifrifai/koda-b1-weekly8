using System;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.Resilience;
using Microsoft.Extensions.Logging;

namespace KodaEWallet.Infrastructure.External;

public sealed class SimulatedPaymentGatewayClient(
    ResiliencePolicy resiliencePolicy,
    ILogger<SimulatedPaymentGatewayClient> logger
) : IPaymentGatewayClient
{
    public Task<GatewayVerificationResult> VerifyTopUpSettlementAsync(string providerReference, decimal amount, CancellationToken ct)
	{
		return resiliencePolicy.ExecuteAsync("PaymentGateway.VerifySettlement", async token =>
		{
			await Task.Delay(5, token);

			logger.LogInformation(
				"Payment gateway memverifikasi settlement: ProviderReference={ProviderReference}, Amount={Amount}",
				providerReference, amount);

			return new GatewayVerificationResult(
				IsSettled: true,
				GatewayReference: providerReference,
				VerifiedAtUtc: DateTime.UtcNow);
		}, ct);
	}
}
