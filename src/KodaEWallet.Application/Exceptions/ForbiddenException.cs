using System;

namespace KodaEWallet.Application.Exceptions;

public sealed class ForbiddenException(string message) : AppException(message, 403)
{
}
