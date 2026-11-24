using System;

namespace KodaEWallet.Application.DTOs.Users;

public class UserDetailResponse : UserResponse
{
	public string? WalletNumber { get; init; }
}
