using System;
using System.ComponentModel.DataAnnotations;

namespace KodaEWallet.Application.DTOs.Auth;

public class ForgotPasswordRequest
{
	[Required(ErrorMessage = "Email wajib diisi")]
	[EmailAddress(ErrorMessage = "Format email tidak valid")]
	public string Email { get; init; } = "";
}
