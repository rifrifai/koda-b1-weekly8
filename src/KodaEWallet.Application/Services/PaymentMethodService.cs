using System;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.Repositories;
using Microsoft.Extensions.Logging;

namespace KodaEWallet.Application.Services;

public class PaymentMethodService(
	IPaymentMethodRepository repository,
	ICacheService cache,
	ILogger<PaymentMethodService> logger) : IPaymentMethodService
{
	public const string ActiveCacheKey = "payment-methods:active";
	private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);
	public async Task<List<PaymentMethodResponse>> GetActiveAsync(CancellationToken ct)
	{
		return await cache.GetOrSetAsync(ActiveCacheKey, async token =>
		{
			logger.LogInformation("Cache miss untuk {CacheKey}, memuat daftar metode pembayaran dari database", ActiveCacheKey);
			return await repository.GetActiveAsync(token);
		}, CacheTtl, ct);
	} 
}