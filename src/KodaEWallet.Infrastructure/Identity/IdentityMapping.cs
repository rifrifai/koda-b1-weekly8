using System;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Infrastructure.Identity;

internal static class IdentityMapping
{
	public static UserResponse ToResponse(this AppUser user) => new()
	{
		Id = user.Id,
		UserName = user.UserName ?? "",
		FullName = user.FullName,
		Email = user.Email ?? "",
		PhoneNumber = user.PhoneNumber ?? "",
		Status = user.Status,
		CreatedAtUtc = user.CreatedAtUtc
	};

	public static MeResponse ToMe(this AppUser user, string role) => new()
	{
		Id = user.Id,
		UserName = user.UserName ?? "",
		FullName = user.FullName,
		Email = user.Email ?? "",
		PhoneNumber = user.PhoneNumber ?? "",
		Status = user.Status,
		CreatedAtUtc = user.CreatedAtUtc,
		Role = role
	};
}