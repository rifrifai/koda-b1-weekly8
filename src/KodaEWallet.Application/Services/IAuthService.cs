using System;
using KodaEWallet.Application.DTOs.Auth;
using KodaEWallet.Application.DTOs.Users;

namespace KodaEWallet.Application.Services;

public interface IAuthService
{
	Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
	Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
	Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct);
	Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
	Task ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken ct);
}