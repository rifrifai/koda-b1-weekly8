using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Application.Repositories;

public interface IUserRepository
{
	Task<bool> ExistsAsync(long id, CancellationToken ct);
	Task<bool> PhoneExistsAsync(string phoneNumber, long exceptUserId, CancellationToken ct);
	Task<Dictionary<long, string>> GetFullNamesAsync(IReadOnlyCollection<long> userIds, CancellationToken ct);
	Task<PagedResponse<UserResponse>> SearchCustomersAsync(UserListQuery query, CancellationToken ct);
	Task<UserDetailResponse?> GetCustomerDetailAsync(long id, CancellationToken ct);
	Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken ct);
}
