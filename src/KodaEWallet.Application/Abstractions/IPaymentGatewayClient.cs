using System;

namespace KodaEWallet.Application.Abstractions;

public sealed record GatewayVerificationResult(
    bool IsSettled, 
    string GatewayReference, 
    DateTime VerifiedAtUtc
);
public interface IPaymentGatewayClient
{
	Task<GatewayVerificationResult> VerifyTopUpSettlementAsync(string providerReference, decimal amount, CancellationToken ct);
}
