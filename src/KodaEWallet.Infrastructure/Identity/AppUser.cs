using System;
using KodaEWallet.Domain.Constants;
using Microsoft.AspNetCore.Identity;

namespace KodaEWallet.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<long>
{
    public static AppUser Create(string fullName, string userName, string email, string phoneNumber) => new()
	{
		FullName = fullName,
		UserName = userName,
		Email = email,
		PhoneNumber = phoneNumber,
		Status = UserStatus.Active,
		CreatedAtUtc = DateTime.UtcNow
	};

    public string FullName { get; private set; } = "";
	public string Status { get; private set; } = UserStatus.Active;
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime? UpdatedAtUtc { get; private set; }
    public void UpdateFullName(string fullName)
	{
		FullName = fullName;
		UpdatedAtUtc = DateTime.UtcNow;
	}

	public void SetStatus(string status)
	{
		Status = status;
		UpdatedAtUtc = DateTime.UtcNow;
	}
}
