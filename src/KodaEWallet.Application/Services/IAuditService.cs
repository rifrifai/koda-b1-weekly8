using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.AuditLogs;

namespace KodaEWallet.Application.Services;

public interface IAuditService
{
	Task<PagedResponse<AuditLogResponse>> GetPageAsync(int page, int pageSize, CancellationToken ct);
}