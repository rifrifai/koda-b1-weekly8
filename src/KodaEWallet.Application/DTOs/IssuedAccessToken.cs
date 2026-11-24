using System;

namespace KodaEWallet.Application.DTOs;

public sealed record IssuedAccessToken(
	string AccessToken,
	DateTimeOffset ExpiredAtUtc
);
