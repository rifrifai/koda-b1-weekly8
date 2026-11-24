using System;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KodaEWallet.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/payment-methods")]
public class PaymentMethodsController(IPaymentMethodService service) : ControllerBase
{
	[HttpGet]
	public async Task<ActionResult<List<PaymentMethodResponse>>> GetActive(CancellationToken ct)
	{
		return Ok(await service.GetActiveAsync(ct));
	}
}
