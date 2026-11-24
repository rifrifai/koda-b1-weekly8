using System;

namespace KodaEWallet.Domain.Exceptions;

public sealed class InsufficientBalanceException() : Exception("Saldo tidak mencukupi")
{
}

