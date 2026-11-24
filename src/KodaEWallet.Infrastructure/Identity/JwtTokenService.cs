using System;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Services;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace KodaEWallet.Infrastructure.Identity;

public class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;
    public IssuedAccessToken IssueAccessToken(MeResponse user)
    {
        var now = DateTimeOffset.UtcNow;
		var expiredAtUtc = now.AddMinutes(_options.AccessTokenMinutes);

		var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(_options.SigningKeyBase64));
		var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

		var claims = new List<Claim>
		{
			new(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
			new(JwtRegisteredClaimNames.Email, user.Email),
			new(JwtRegisteredClaimNames.Name, user.UserName),
			new("role", user.Role),
			new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
			new(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
		};

		var jwt = new JwtSecurityToken(
			issuer: _options.Issuer,
			audience: _options.Audience,
			claims: claims,
			notBefore: now.UtcDateTime,
			expires: expiredAtUtc.UtcDateTime,
			signingCredentials: signingCredentials);

		return new IssuedAccessToken(new JwtSecurityTokenHandler().WriteToken(jwt), expiredAtUtc);
    }
}
