using System;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.Repositories;

namespace KodaEWallet.Application.Services;

public class PaymentMethodService(IPaymentMethodRepository repository) : IPaymentMethodService
{
	public Task<List<PaymentMethodResponse>> GetActiveAsync(CancellationToken ct) => repository.GetActiveAsync(ct);
}