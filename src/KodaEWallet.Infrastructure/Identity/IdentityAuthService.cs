using System;
using KodaEWallet.Application.DTOs.Auth;
using KodaEWallet.Application.DTOs.Users;
using KodaEWallet.Application.Exceptions;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using KodaEWallet.Domain.Constants;
using KodaEWallet.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace KodaEWallet.Infrastructure.Identity;

public sealed class IdentityAuthService(
	UserManager<AppUser> userManager,
	IUserRepository users,
	IWalletRepository wallets,
	IJwtTokenService tokens,
	IUnitOfWork uow,
	IConfiguration config,
	ILogger<IdentityAuthService> logger) : IAuthService
{
	public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
	{
		string phone = request.PhoneNumber.Trim();
		if (await users.PhoneExistsAsync(phone, 0, ct))
			throw new ConflictException("Nomor telepon sudah digunakan");

		await using var tx = await uow.BeginTransactionAsync(ct);

		var user = AppUser.Create(request.FullName.Trim(), request.UserName.Trim(), request.Email.Trim(), phone);
		(await userManager.CreateAsync(user, request.Password)).ThrowIfFailed();
		(await userManager.AddToRoleAsync(user, AppRoles.Customer)).ThrowIfFailed();

		wallets.Add(Wallet.Create(user.Id, $"WAL{user.Id:D3}"));
		await uow.SaveChangesAsync(ct);
		await tx.CommitAsync(ct);

		return user.ToResponse();
	}

	public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
	{
		string identifier = request.Identifier.Trim();
		AppUser? user = identifier.Contains('@')
			? await userManager.FindByEmailAsync(identifier)
			: await userManager.FindByNameAsync(identifier);

		if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
			throw new UnauthorizedException("Email/username atau password salah");
		if (user.Status != UserStatus.Active)
			throw new ForbiddenException("Akun Anda ditangguhkan. Hubungi admin");

		string role = (await userManager.GetRolesAsync(user)).FirstOrDefault() ?? AppRoles.Customer;
		MeResponse me = user.ToMe(role);
		var token = tokens.IssueAccessToken(me);

		return new AuthResponse
		{
			AccessToken = token.AccessToken,
			ExpiresAtUtc = token.ExpiredAtUtc,
			User = me
		};
	}

	public async Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct)
	{
		AppUser? user = await userManager.FindByEmailAsync(request.Email.Trim());
		string? token = null;

		if (user is not null && user.Status == UserStatus.Active)
		{
			token = await userManager.GeneratePasswordResetTokenAsync(user);
			logger.LogInformation("Token reset password dibuat untuk user {UserId} (email belum terhubung)", user.Id);
		}

		bool expose = config["Auth:ExposeResetToken"] == "true";
		return new ForgotPasswordResponse
		{
			Message = "Jika email terdaftar, instruksi reset password akan dikirim.",
			ResetToken = expose ? token : null
		};
	}

	public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
	{
		AppUser user = await userManager.FindByEmailAsync(request.Email.Trim())
			?? throw new BadRequestException("Email atau token tidak valid");

		(await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword)).ThrowIfFailed();
	}

	public async Task ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken ct)
	{
		AppUser user = await userManager.FindByIdAsync(userId.ToString())
			?? throw new NotFoundException("User tidak ditemukan");

		(await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword)).ThrowIfFailed();
	}
}
