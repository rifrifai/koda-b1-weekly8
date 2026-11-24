using System;

namespace KodaEWallet.Application.DTOs.Users;

public class UserResponse
{
	public long Id { get; init; }
	public string UserName { get; init; } = "";
	public string FullName { get; init; } = "";
	public string Email { get; init; } = "";
	public string PhoneNumber { get; init; } = "";
	public string Status { get; init; } = "";
	public DateTime CreatedAtUtc { get; init; }
}
