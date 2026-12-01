using System;
using KodaEWallet.Application.Abstractions;
using KodaEWallet.Application.Common;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Exceptions;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace KodaEWallet.Infrastructure.Identity;

public sealed class IdentityUserService(
	UserManager<AppUser> userManager,
	IUserRepository users,
	IAuditRepository audits,
	IUnitOfWork uow,
	ICacheService cache,
	ILogger<IdentityUserService> logger) : IUserService
{
	public const string AdminSummaryCacheKey = "admin:summary";
	public static string UserMeCacheKey(long userId) => $"user:me:{userId}";

	public async Task<Result<MeResponse>> GetMeAsync(long userId, CancellationToken ct)
	{
		string key = UserMeCacheKey(userId);
		MeResponse? cached = await cache.GetAsync<MeResponse>(key, ct);
		if (cached is not null)
		{
			return cached;
		}

		AppUser? user = await userManager.FindByIdAsync(userId.ToString());
		if (user is null)
		{
			return Error.NotFound($"User dengan id {userId} tidak ditemukan");
		}

		MeResponse me = user.ToMe(await GetRoleAsync(user));
		await cache.SetAsync(key, me, TimeSpan.FromMinutes(5), ct);
		return me;
	}

	public async Task<Result<UserDetailResponse>> GetDetailAsync(long id, CancellationToken ct)
	{
		UserDetailResponse? detail = await users.GetCustomerDetailAsync(id, ct);
		if (detail is null)
		{
			return Error.NotFound($"User dengan id {id} tidak ditemukan");
		}
		return detail;
	}

	public async Task<Result<AdminSummaryResponse>> GetSummaryAsync(CancellationToken ct)
	{
		AdminSummaryResponse summary = await cache.GetOrSetAsync(
			AdminSummaryCacheKey,
			token => users.GetSummaryAsync(token),
			TimeSpan.FromMinutes(1),
			ct);

		return summary;
	}

	public async Task<Result<PagedResponse<UserResponse>>> SearchAsync(UserListQuery query, CancellationToken ct) =>
		await users.SearchCustomersAsync(query, ct);

	public async Task<Result<MeResponse>> UpdateProfileAsync(long userId, UpdateProfileRequest request, CancellationToken ct)
	{
		AppUser? user = await userManager.FindByIdAsync(userId.ToString());
		if (user is null)
		{
			return Error.NotFound($"User dengan id {userId} tidak ditemukan");
		}

		string phone = request.PhoneNumber.Trim();
		if (await users.PhoneExistsAsync(phone, userId, ct))
		{
			return Error.Conflict("Nomor telepon sudah digunakan");
		}

		user.UpdateFullName(request.FullName.Trim());
		(await userManager.SetEmailAsync(user, request.Email.Trim())).ThrowIfFailed();
		(await userManager.SetPhoneNumberAsync(user, phone)).ThrowIfFailed();
		(await userManager.UpdateAsync(user)).ThrowIfFailed();

		await cache.RemoveAsync(UserMeCacheKey(userId), ct);
		logger.LogInformation("Profil diperbarui untuk UserId={UserId}", userId);

		return user.ToMe(await GetRoleAsync(user));
	}

	public async Task<Result<UserDetailResponse>> UpdateStatusAsync(long adminId, long id, UpdateUserStatusRequest request, CancellationToken ct)
	{
		if (adminId == id)
		{
			return Error.Validation("Tidak bisa mengubah status akun sendiri");
		}

		Result<UserDetailResponse> existing = await GetDetailAsync(id, ct);
		if (existing.IsFailure)
		{
			return existing.Error;
		}

		AppUser? user = await userManager.FindByIdAsync(id.ToString());
		if (user is null)
		{
			return Error.NotFound($"User dengan id {id} tidak ditemukan");
		}

		string oldStatus = user.Status;
		if (oldStatus != request.Status)
		{
			user.SetStatus(request.Status);
			audits.Add(AuditLog.Create(AuditAction.UserStatusChanged, id.ToString(), AuditOutcome.Success,
				$"Status akun diubah dari {oldStatus} ke {request.Status}", adminId, null, "User"));
			await uow.SaveChangesAsync(ct);

			await cache.RemoveAsync(UserMeCacheKey(id), ct);
			await cache.RemoveAsync(AdminSummaryCacheKey, ct);
			logger.LogInformation(
				"Status akun diubah oleh AdminId={AdminId}: TargetUserId={TargetUserId}, OldStatus={OldStatus}, NewStatus={NewStatus}",
				adminId, id, oldStatus, request.Status);
		}

		return await GetDetailAsync(id, ct);
	}

	private async Task<string> GetRoleAsync(AppUser user) =>
		(await userManager.GetRolesAsync(user)).FirstOrDefault() ?? AppRoles.Customer;
}
