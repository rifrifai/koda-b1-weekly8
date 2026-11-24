using System;

namespace KodaEWallet.Application.Exceptions;

public sealed class NotFoundException(string message) : AppException(message, 404)
{
}
