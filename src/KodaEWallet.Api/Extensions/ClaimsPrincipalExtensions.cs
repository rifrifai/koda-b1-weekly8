using System.Security.Claims;
using KodaEWallet.Application.Exceptions;

namespace KodaEWallet.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static long GetUserId(this ClaimsPrincipal user)
	{
		string? value = user.FindFirstValue("sub");
		return long.TryParse(value, out long id) ? id : throw new UnauthorizedException("Token tidak valid");
	}
}
