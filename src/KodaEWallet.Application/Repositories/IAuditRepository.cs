using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.AuditLogs;
using KodaEWallet.Domain.Entities;

namespace KodaEWallet.Application.Repositories;

public interface IAuditRepository
{
	void Add(AuditLog log);
	Task<PagedResponse<AuditLogResponse>> GetPageAsync(int page, int pageSize, CancellationToken ct);
}