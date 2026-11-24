using System;
using System.ComponentModel.DataAnnotations;

namespace KodaEWallet.Application.DTOs.Auth;

public class ChangePasswordRequest
{
	[Required(ErrorMessage = "Password saat ini wajib diisi")]
	public string CurrentPassword { get; init; } = "";

	[Required(ErrorMessage = "Password baru wajib diisi")]
	[StringLength(100, MinimumLength = 8, ErrorMessage = "Password 8-100 karakter")]
	public string NewPassword { get; init; } = "";
}
