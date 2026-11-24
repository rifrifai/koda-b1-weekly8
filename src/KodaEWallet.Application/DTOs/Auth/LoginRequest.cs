using System;
using System.ComponentModel.DataAnnotations;

namespace KodaEWallet.Application.DTOs.Auth;

public class LoginRequest
{
	[Required(ErrorMessage = "Email atau username wajib diisi")]
	[StringLength(150)]
	public string Identifier { get; init; } = "";

	[Required(ErrorMessage = "Password wajib diisi")]
	[StringLength(100)]
	public string Password { get; init; } = "";
}
