using System;

namespace KodaEWallet.Application.Abstractions;

public interface ICorrelationContext
{
    string CorrelationId { get; set; }
}
