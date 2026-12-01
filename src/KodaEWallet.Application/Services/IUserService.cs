using System;
using KodaEWallet.Application.Common;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Application.Services;

public interface IUserService
{
	Task<Result<MeResponse>> GetMeAsync(long userId, CancellationToken ct);
	Task<Result<MeResponse>> UpdateProfileAsync(long userId, UpdateProfileRequest request, CancellationToken ct);

	Task<Result<PagedResponse<UserResponse>>> SearchAsync(UserListQuery query, CancellationToken ct);
	Task<Result<UserDetailResponse>> GetDetailAsync(long id, CancellationToken ct);
	Task<Result<UserDetailResponse>> UpdateStatusAsync(long adminId, long id, UpdateUserStatusRequest request, CancellationToken ct);
	Task<Result<AdminSummaryResponse>> GetSummaryAsync(CancellationToken ct);
	// Task<MeResponse> GetMeAsync(long userId, CancellationToken ct);
	// Task<MeResponse> UpdateProfileAsync(long userId, UpdateProfileRequest request, CancellationToken ct);

	// Task<PagedResponse<UserResponse>> SearchAsync(UserListQuery query, CancellationToken ct);
	// Task<UserDetailResponse> GetDetailAsync(long id, CancellationToken ct);
	// Task<UserDetailResponse> UpdateStatusAsync(long adminId, long id, UpdateUserStatusRequest request, CancellationToken ct);
	// Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken ct);
}