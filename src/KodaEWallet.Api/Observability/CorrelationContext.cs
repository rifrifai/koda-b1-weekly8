using System;
using KodaEWallet.Application.Abstractions;

namespace KodaEWallet.Api.Observability;

public sealed class CorrelationContext : ICorrelationContext
{
    public string CorrelationId { get; set; } = string.Empty;
}
