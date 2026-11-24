using System;

namespace KodaEWallet.Application.DTOs.Auth;

public class ForgotPasswordResponse
{
	public string Message { get; init; } = "";
	public string? ResetToken { get; init; }
}
