using System;

namespace KodaEWallet.Application.DTOs.Users;

public class MeResponse : UserResponse
{
	public string Role { get; init; } = "";
}
