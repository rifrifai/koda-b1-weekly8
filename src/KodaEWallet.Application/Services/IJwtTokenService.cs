using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Application.Services;

public interface IJwtTokenService
{
	IssuedAccessToken IssueAccessToken(MeResponse user);
}
