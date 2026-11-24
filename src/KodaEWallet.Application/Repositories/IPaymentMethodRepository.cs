using System;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Domain.Entities;

namespace KodaEWallet.Application.Repositories;

public interface IPaymentMethodRepository
{
	Task<List<PaymentMethodResponse>> GetActiveAsync(CancellationToken ct);
	Task<PaymentMethod?> GetActiveByCodeAsync(string code, CancellationToken ct);
}
