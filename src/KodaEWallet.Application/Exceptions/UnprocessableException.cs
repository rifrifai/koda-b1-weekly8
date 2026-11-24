using System;

namespace KodaEWallet.Application.Exceptions;

public sealed class UnprocessableException(string message) : AppException(message, 422)
{
}
