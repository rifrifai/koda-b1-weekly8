using System;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Security;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Infrastructure.Identity;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Repositories;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
	public Task<bool> ExistsAsync(long id, CancellationToken ct) =>
		db.Users.AnyAsync(u => u.Id == id, ct);

	public async Task<Dictionary<long, string>> GetFullNamesAsync(IReadOnlyCollection<long> userIds, CancellationToken ct)
	{
		long[] ids = userIds.Distinct().ToArray();
		return await db.Users.AsNoTracking()
			.Where(x => ids.Contains(x.Id))
			.ToDictionaryAsync(x => x.Id, x => x.FullName, ct);
	}

	public Task<bool> PhoneExistsAsync(string phoneNumber, long exceptUserId, CancellationToken ct) =>
		db.Users.AnyAsync(u => u.Id != exceptUserId && u.PhoneNumber == phoneNumber, ct);

	private IQueryable<AppUser> Customers() =>
		db.Users.AsNoTracking().Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
			db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Customer)));

	public async Task<PagedResponse<UserResponse>> SearchCustomersAsync(UserListQuery query, CancellationToken ct)
	{
		IQueryable<AppUser> q = Customers();

		if (!string.IsNullOrWhiteSpace(query.Search))
		{
			string search = query.Search.Trim();
			q = q.Where(u => u.FullName.Contains(search) || u.UserName!.Contains(search) || u.Email!.Contains(search));
		}
		if (query.Status != null)
		{
			string status = query.Status;
			q = q.Where(u => u.Status == status);
		}

		int total = await q.CountAsync(ct);

		List<UserResponse> items = await q
			.OrderByDescending(u => u.CreatedAtUtc).ThenByDescending(u => u.Id)
			.Skip((query.Page - 1) * query.PageSize)
			.Take(query.PageSize)
			.Select(u => new UserResponse
			{
				Id = u.Id,
				UserName = u.UserName ?? "",
				FullName = u.FullName,
				Email = u.Email ?? "",
				PhoneNumber = u.PhoneNumber ?? "",
				Status = u.Status,
				CreatedAtUtc = u.CreatedAtUtc
			})
			.ToListAsync(ct);

		return new PagedResponse<UserResponse>
		{
			Page = query.Page,
			PageSize = query.PageSize,
			TotalCount = total,
			Items = items
		};
	}

	public Task<UserDetailResponse?> GetCustomerDetailAsync(long id, CancellationToken ct) =>
		Customers()
			.Where(u => u.Id == id)
			.Select(u => new UserDetailResponse
			{
				Id = u.Id,
				UserName = u.UserName ?? "",
				FullName = u.FullName,
				Email = u.Email ?? "",
				PhoneNumber = u.PhoneNumber ?? "",
				Status = u.Status,
				CreatedAtUtc = u.CreatedAtUtc,
				WalletNumber = db.Wallets.Where(w => w.UserId == u.Id).Select(w => w.WalletNumber).FirstOrDefault()
			})
			.FirstOrDefaultAsync(ct);

	public async Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken ct)
	{
		IQueryable<AppUser> q = Customers();
		DateTime now = DateTime.UtcNow;
		var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

		return new AdminSummaryResponse
		{
			TotalUsers = await q.CountAsync(ct),
			ActiveUsers = await q.CountAsync(u => u.Status == UserStatus.Active, ct),
			SuspendedUsers = await q.CountAsync(u => u.Status == UserStatus.Suspended, ct),
			NewThisMonth = await q.CountAsync(u => u.CreatedAtUtc >= monthStart, ct)
		};
	}
}
