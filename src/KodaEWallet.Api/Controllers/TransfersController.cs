using System;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KodaEWallet.Api.Controllers;

[ApiController]
[Authorize(Policy = AppPolicies.CanUseWallet)]
[EnableRateLimiting("wallet-transactions")]
[Route("api/v1/transfers")]
public class TransfersController(IWalletService service) : ControllerBase
{
	[HttpPost]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
	public async Task<ActionResult<TransferResponse>> Transfer(TransferRequest request, CancellationToken ct)
	{
		return Ok(await service.TransferAsync(User.GetUserId(), request, ct));
	}
}
