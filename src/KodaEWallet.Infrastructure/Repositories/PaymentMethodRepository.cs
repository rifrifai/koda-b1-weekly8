using System;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Repositories;

public sealed class PaymentMethodRepository(AppDbContext db) : IPaymentMethodRepository
{
	public Task<List<PaymentMethodResponse>> GetActiveAsync(CancellationToken ct) => db.PaymentMethods.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Id).Select(p => new PaymentMethodResponse
	{
		Id = p.Id,
		Code = p.Code,
		Name = p.Name,
		ProviderName = p.ProviderName
	}).ToListAsync(ct);

	public Task<PaymentMethod?> GetActiveByCodeAsync(string code, CancellationToken ct) => db.PaymentMethods.FirstOrDefaultAsync(p => p.Code == code && p.IsActive, ct);
}