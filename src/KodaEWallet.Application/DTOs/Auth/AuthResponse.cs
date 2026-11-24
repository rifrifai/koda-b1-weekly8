using System;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Application.DTOs.Auth;

public class AuthResponse
{
	public string AccessToken { get; init; } = "";
	public string TokenType { get; init; } = "Bearer";
	public DateTimeOffset ExpiresAtUtc { get; init; }
	public MeResponse User { get; init; } = new();
}
