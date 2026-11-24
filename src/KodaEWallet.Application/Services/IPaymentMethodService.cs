using System;
using KodaEWallet.Application.DTOs.Payments;

namespace KodaEWallet.Application.Services;

public interface IPaymentMethodService
{
	Task<List<PaymentMethodResponse>> GetActiveAsync(CancellationToken ct);
}
