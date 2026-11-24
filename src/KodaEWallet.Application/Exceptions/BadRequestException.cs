using System;

namespace KodaEWallet.Application.Exceptions;

public sealed class BadRequestException(string message) : AppException(message, 400)
{
}

