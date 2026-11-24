using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.AuditLogs;
using KodaEWallet.Application.Repositories;

namespace KodaEWallet.Application.Services;

public class AuditService(IAuditRepository repository) : IAuditService
{
    public Task<PagedResponse<AuditLogResponse>> GetPageAsync(int page, int pageSize, CancellationToken ct) => repository.GetPageAsync(page, pageSize, ct);
}
