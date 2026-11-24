using System;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Application.DTOs.Auth;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KodaEWallet.Api.Controllers;


[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService service) : ControllerBase
{
	[HttpPost("register")]
	[AllowAnonymous]
	[EnableRateLimiting("auth-register")]
	[ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
	public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
	{
		UserResponse user = await service.RegisterAsync(request, ct);
		return StatusCode(StatusCodes.Status201Created, user);
	}

	[HttpPost("login")]
	[AllowAnonymous]
	[EnableRateLimiting("auth-login")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
	{
		return Ok(await service.LoginAsync(request, ct));
	}

	[HttpPost("forgot-password")]
	[AllowAnonymous]
	[EnableRateLimiting("auth-password")]
	public async Task<ActionResult<ForgotPasswordResponse>> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
	{
		return Ok(await service.ForgotPasswordAsync(request, ct));
	}

	[HttpPost("reset-password")]
	[AllowAnonymous]
	[EnableRateLimiting("auth-password")]
	public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
	{
		await service.ResetPasswordAsync(request, ct);
		return Ok(new { message = "Password berhasil direset. Silakan masuk." });
	}

	[HttpPost("change-password")]
	[Authorize]
	[EnableRateLimiting("auth-password")]
	public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
	{
		await service.ChangePasswordAsync(User.GetUserId(), request, ct);
		return Ok(new { message = "Password berhasil diubah." });
	}
}