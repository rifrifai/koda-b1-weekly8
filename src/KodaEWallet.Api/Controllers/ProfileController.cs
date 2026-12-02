using System;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KodaEWallet.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/profile")]
public class ProfileController(IUserService service) : ControllerBase
{
	[HttpGet]
	public async Task<ActionResult<MeResponse>> Get(CancellationToken ct)
	{
		return (await service.GetMeAsync(User.GetUserId(), ct)).ToActionResult(this);
	}

	[HttpPut]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
	public async Task<ActionResult<MeResponse>> Update(UpdateProfileRequest request, CancellationToken ct)
	{
		return (await service.UpdateProfileAsync(User.GetUserId(), request, ct)).ToActionResult(this);
	}
}