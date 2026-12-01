using System;
using KodaEWallet.Application.DTOs.Auth;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.DTOs.Wallets;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Identity;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KodaEWallet.Infrastructure.Seeding;

public static class DbSeeder
{
	public static async Task SeedRolesAsync(IServiceProvider services)
	{
		using IServiceScope scope = services.CreateScope();
		var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<long>>>();

		foreach (string role in new[] { AppRoles.Customer, AppRoles.Admin })
		{
			if (!await roleManager.RoleExistsAsync(role))
			{
				(await roleManager.CreateAsync(new IdentityRole<long>(role))).ThrowIfFailed();
			}
		}
	}

	public static async Task SeedDevelopmentDataAsync(IServiceProvider services, IConfiguration config, CancellationToken ct = default)
	{
		using IServiceScope scope = services.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
		var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
		var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
		var walletService = scope.ServiceProvider.GetRequiredService<IWalletService>();

		if (await db.Users.AnyAsync(ct))
		{
			return;
		}

		string? adminPassword = config["Seed:AdminPassword"];
		string? customerPassword = config["Seed:CustomerPassword"];
		if (string.IsNullOrWhiteSpace(adminPassword) || string.IsNullOrWhiteSpace(customerPassword))
		{
			throw new InvalidOperationException("Seed:AdminPassword dan Seed:CustomerPassword belum diisi (pakai user-secrets atau env Seed__AdminPassword / Seed__CustomerPassword)");
		}

		db.PaymentMethods.AddRange(
			PaymentMethod.Create("BANK_TRANSFER", "Transfer bank", "Simulasi Bank"),
			PaymentMethod.Create("QRIS", "QRIS", "Simulasi QRIS"));
		await db.SaveChangesAsync(ct);

		var admin = AppUser.Create("Admin KodaWallet", "admin", "admin@kodawallet.com", "0811111111111");
		(await userManager.CreateAsync(admin, adminPassword)).ThrowIfFailed();
		(await userManager.AddToRoleAsync(admin, AppRoles.Admin)).ThrowIfFailed();

		(string FullName, string UserName, string Phone)[] customers =
		[
			("Nadia Putri", "nadia", "081234567890"),
			("Bima Pratama", "bima", "081234567891"),
			("Rina Maharani", "rina", "081234567892"),
			("Hendra Wijaya", "hendra", "081234567893"),
			("Dian Ayu", "dian", "081234567894")
		];
		var ids = new List<long>();
		foreach (var c in customers)
		{
			UserResponse user = await authService.RegisterAsync(new RegisterRequest
			{
				FullName = c.FullName,
				UserName = c.UserName,
				Email = $"{c.UserName}@example.com",
				PhoneNumber = c.Phone,
				Password = customerPassword
			}, ct);
			ids.Add(user.Id);
		}

		await TopUpPaidAsync(ids[0], 1_500_000, "BANK_TRANSFER", "Transfer bank");
		await TopUpPaidAsync(ids[1], 500_000, "QRIS", "QRIS");
		await TopUpPaidAsync(ids[2], 400_000, "BANK_TRANSFER", "Transfer bank");
		await TopUpPaidAsync(ids[3], 100_000, "QRIS", "QRIS");

		await TransferAsync(ids[0], ids[1], 75_000, "Bayar makan siang");
		await TransferAsync(ids[2], ids[0], 120_000, "Patungan hadiah");
		await TransferAsync(ids[1], ids[2], 50_000, "Bayar kas");

		var pendingTopUp = await walletService.RequestTopUpAsync(ids[4], new CreateTopUpRequest
		{
			Amount = 250_000,
			PaymentMethodCode = "QRIS",
			Description = "Top up melalui QRIS"
		}, ct);
		if (pendingTopUp.IsFailure)
			throw new InvalidOperationException(pendingTopUp.Error.Message);

		var suspendResult = await userService.UpdateStatusAsync(admin.Id, ids[3], new UpdateUserStatusRequest { Status = UserStatus.Suspended }, ct);
		if (suspendResult.IsFailure)
			throw new InvalidOperationException(suspendResult.Error.Message);

		async Task TopUpPaidAsync(long userId, decimal amount, string code, string methodName)
		{
			var request = await walletService.RequestTopUpAsync(userId, new CreateTopUpRequest
			{
				Amount = amount,
				PaymentMethodCode = code,
				Description = $"Top up melalui {methodName}"
			}, ct);
			if (request.IsFailure)
				throw new InvalidOperationException(request.Error.Message);

			var confirm = await walletService.ConfirmTopUpAsync(userId, request.Value.TopUpRequestId, 0, ct);
			if (confirm.IsFailure)
				throw new InvalidOperationException(confirm.Error.Message);
		}

		async Task TransferAsync(long fromUserId, long toUserId, decimal amount, string description)
		{
			var receiver = await walletService.GetWalletAsync(toUserId, ct);
			if (receiver.IsFailure)
				throw new InvalidOperationException(receiver.Error.Message);

			var transfer = await walletService.TransferAsync(fromUserId, new TransferRequest
			{
				ReceiverWalletNumber = receiver.Value.WalletNumber,
				Amount = amount,
				Description = description
			}, ct);
			if (transfer.IsFailure)
				throw new InvalidOperationException(transfer.Error.Message);
		}
	}
}
