using System;
using System.ComponentModel.DataAnnotations;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Application.DTOs;
using KodaEWallet.Application.DTOs.Mutations;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Transactions;
using KodaEWallet.Application.DTOs.Wallets;
using KodaEWallet.Application.Security;
using KodaEWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KodaEWallet.Api.Controllers;

[ApiController]
[Authorize(Policy = AppPolicies.CanUseWallet)]
[Route("api/v1/wallets")]
public class WalletsController(IWalletService service) : ControllerBase
{
	[HttpGet("me")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	public async Task<ActionResult<WalletResponse>> GetMyWallet(CancellationToken ct)
	{
		return Ok(await service.GetWalletAsync(User.GetUserId(), ct));
	}

	[HttpPost("me/topups")]
	[EnableRateLimiting("wallet-transactions")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	public async Task<ActionResult<TopUpResponse>> RequestTopUp(CreateTopUpRequest request, CancellationToken ct)
	{
		return Ok(await service.RequestTopUpAsync(User.GetUserId(), request, ct));
	}

	[HttpGet("recipient")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	public async Task<ActionResult<RecipientResponse>> FindRecipient(
		[FromQuery, Required, StringLength(50)] string query, CancellationToken ct)
	{
		return Ok(await service.FindRecipientAsync(query, ct));
	}

	[HttpGet("me/transactions")]
	public async Task<ActionResult<PagedResponse<TransactionResponse>>> GetTransactions(
		[FromQuery] HistoryQuery query, CancellationToken ct)
	{
		return Ok(await service.GetTransactionsAsync(User.GetUserId(), query, ct));
	}

	[HttpGet("me/mutations")]
	public async Task<ActionResult<PagedResponse<MutationResponse>>> GetMutations(
		[FromQuery] HistoryQuery query, CancellationToken ct)
	{
		return Ok(await service.GetMutationsAsync(User.GetUserId(), query, ct));
	}
}
