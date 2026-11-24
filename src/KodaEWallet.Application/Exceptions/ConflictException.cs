using System;

namespace KodaEWallet.Application.Exceptions;

public sealed class ConflictException(string message) : AppException(message, 409)
{
}
