using System;
using System.ComponentModel.DataAnnotations;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Api.Filters;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KodaEWallet.Api.Controllers;


[ApiController]
[Authorize(Policy = AppPolicies.CanUseWallet)]
[Route("api/v1/topups")]
public class TopUpsController(IWalletService service, IWebHostEnvironment env) : ControllerBase
{
	[HttpPost("{id:long}/confirm")]
	[Idempotent]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
	public async Task<ActionResult<TopUpConfirmResponse>> Confirm(long id, CancellationToken ct, [FromQuery, Range(0, 15000)] int delayMs = 0)
	{
		if (!env.IsDevelopment() && !env.IsEnvironment("Testing"))
		{
			return NotFound();
		}
		return (await service.ConfirmTopUpAsync(User.GetUserId(), id, delayMs, ct)).ToActionResult(this);
	}
}

