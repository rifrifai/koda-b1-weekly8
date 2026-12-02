using System;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KodaEWallet.Api.Controllers;

[ApiController]
[Authorize(Policy = AppPolicies.CanManageUsers)]
[Route("api/v1/users")]
public class UsersController(IUserService service) : ControllerBase
{
	[HttpGet]
	public async Task<ActionResult<PagedResponse<UserResponse>>> Search([FromQuery] UserListQuery query, CancellationToken ct)
	{
		return (await service.SearchAsync(query, ct)).ToActionResult(this);
	}

	[HttpGet("summary")]
	public async Task<ActionResult<AdminSummaryResponse>> Summary(CancellationToken ct)
	{
		return (await service.GetSummaryAsync(ct)).ToActionResult(this);
	}

	[HttpGet("{id:long}")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UserDetailResponse>> GetById(long id, CancellationToken ct)
	{
		return (await service.GetDetailAsync(id, ct)).ToActionResult(this);
	}

	[HttpPut("{id:long}/status")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UserDetailResponse>> UpdateStatus(long id, UpdateUserStatusRequest request, CancellationToken ct)
	{
		return (await service.UpdateStatusAsync(User.GetUserId(), id, request, ct)).ToActionResult(this);
	}
}