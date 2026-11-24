using System;
using System.ComponentModel.DataAnnotations;

namespace KodaEWallet.Application.DTOs.Auth;

public class ResetPasswordRequest
{
	[Required(ErrorMessage = "Email wajib diisi")]
	[EmailAddress(ErrorMessage = "Format email tidak valid")]
	public string Email { get; init; } = "";

	[Required(ErrorMessage = "Token wajib diisi")]
	public string Token { get; init; } = "";

	[Required(ErrorMessage = "Password baru wajib diisi")]
	[StringLength(100, MinimumLength = 8, ErrorMessage = "Password 8-100 karakter")]
	public string NewPassword { get; init; } = "";
}
