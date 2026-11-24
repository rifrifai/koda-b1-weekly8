using System;
using KodaEWallet.Application.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace KodaEWallet.Infrastructure.Identity;

public static class IdentityResultExtensions
{
	public static void ThrowIfFailed(this IdentityResult result)
	{
		if (result.Succeeded)
		{
			return;
		}
		if (result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
		{
			throw new ConflictException("Username atau email sudah digunakan");
		}
		throw new BadRequestException(string.Join("; ", result.Errors.Select(e => e.Description)));
	}
}
