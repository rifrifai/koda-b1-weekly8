using System;
using System.ComponentModel.DataAnnotations;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.AuditLogs;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KodaEWallet.Api.Controllers;

[ApiController]
[Authorize(Policy = AppPolicies.CanManageUsers)]
[Route("api/v1/audit-logs")]
public class AuditLogsController(IAuditService service) : ControllerBase
{
	[HttpGet]
	public async Task<ActionResult<PagedResponse<AuditLogResponse>>> GetPage(
		CancellationToken ct,
		[FromQuery, Range(1, int.MaxValue)] int page = 1,
		[FromQuery, Range(1, 100)] int pageSize = 20)
	{
		return Ok(await service.GetPageAsync(page, pageSize, ct));
	}
}
