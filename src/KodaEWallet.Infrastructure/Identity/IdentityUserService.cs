using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Exceptions;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace KodaEWallet.Infrastructure.Identity;

public sealed class IdentityUserService(
    UserManager<AppUser> userManager,
	IUserRepository users,
	IAuditRepository audits,
	IUnitOfWork uow
) : IUserService
{
    public async Task<MeResponse> GetMeAsync(long userId, CancellationToken ct)
    {
        AppUser user = await FindUserAsync(userId);
		return user.ToMe(await GetRoleAsync(user));
    }

    public async Task<UserDetailResponse> GetDetailAsync(long id, CancellationToken ct)
    {
        return await users.GetCustomerDetailAsync(id, ct)
			?? throw new NotFoundException($"User dengan id {id} tidak ditemukan");
    }

    public Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken ct) => users.GetSummaryAsync(ct);

    public Task<PagedResponse<UserResponse>> SearchAsync(UserListQuery query, CancellationToken ct) => users.SearchCustomersAsync(query, ct);

    public async Task<MeResponse> UpdateProfileAsync(long userId, UpdateProfileRequest request, CancellationToken ct)
    {
		AppUser user = await FindUserAsync(userId);

		string phone = request.PhoneNumber.Trim();
		if (await users.PhoneExistsAsync(phone, userId, ct))
		{
			throw new ConflictException("Nomor telepon sudah digunakan");
		}

		user.UpdateFullName(request.FullName.Trim());
		(await userManager.SetEmailAsync(user, request.Email.Trim())).ThrowIfFailed();
		(await userManager.SetPhoneNumberAsync(user, phone)).ThrowIfFailed();
		(await userManager.UpdateAsync(user)).ThrowIfFailed();

		return user.ToMe(await GetRoleAsync(user));
	}

    public async Task<UserDetailResponse> UpdateStatusAsync(long adminId, long id, UpdateUserStatusRequest request, CancellationToken ct)
    {
        if (adminId == id)
        {
            throw new BadRequestException("Tidak bisa mengubah status akun sendiri");
        }

        await GetDetailAsync(id, ct);
        AppUser user = await FindUserAsync(id);

        string oldStatus = user.Status;
        if (oldStatus != request.Status)
        {
            user.SetStatus(request.Status);
            audits.Add(AuditLog.Create(AuditAction.UserStatusChanged, id.ToString(), AuditOutcome.Success,
                $"Status akun diubah dari {oldStatus} ke {request.Status}", adminId, null, "User"));
            await uow.SaveChangesAsync(ct);
        }
        return await GetDetailAsync(id, ct);
    }

    private async Task<AppUser> FindUserAsync(long id) =>
		await userManager.FindByIdAsync(id.ToString())
			?? throw new NotFoundException($"User dengan id {id} tidak ditemukan");

	private async Task<string> GetRoleAsync(AppUser user) =>
		(await userManager.GetRolesAsync(user)).FirstOrDefault() ?? AppRoles.Customer;
}
