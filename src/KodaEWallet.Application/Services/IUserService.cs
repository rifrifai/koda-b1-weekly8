using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Application.Services;

public interface IUserService
{
	Task<MeResponse> GetMeAsync(long userId, CancellationToken ct);
	Task<MeResponse> UpdateProfileAsync(long userId, UpdateProfileRequest request, CancellationToken ct);

	Task<PagedResponse<UserResponse>> SearchAsync(UserListQuery query, CancellationToken ct);
	Task<UserDetailResponse> GetDetailAsync(long id, CancellationToken ct);
	Task<UserDetailResponse> UpdateStatusAsync(long adminId, long id, UpdateUserStatusRequest request, CancellationToken ct);
	Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken ct);
}