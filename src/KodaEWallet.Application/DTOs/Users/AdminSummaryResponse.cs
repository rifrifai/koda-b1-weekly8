using System;

namespace KodaEWallet.Application.DTOs.Users;

public class AdminSummaryResponse
{
	public int TotalUsers { get; init; }
	public int ActiveUsers { get; init; }
	public int SuspendedUsers { get; init; }
	public int NewThisMonth { get; init; }
}
