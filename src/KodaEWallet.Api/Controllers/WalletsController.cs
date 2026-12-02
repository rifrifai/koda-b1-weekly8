using System;
using System.ComponentModel.DataAnnotations;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Api.Filters;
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
		return (await service.GetWalletAsync(User.GetUserId(), ct)).ToActionResult(this);
	}

	[HttpPost("me/topups")]
	[Idempotent]
	[EnableRateLimiting("wallet-transactions")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
	public async Task<ActionResult<TopUpResponse>> RequestTopUp(CreateTopUpRequest request, CancellationToken ct)
	{
		return (await service.RequestTopUpAsync(User.GetUserId(), request, ct)).ToActionResult(this);
	}

	[HttpGet("recipient")]
	[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
	public async Task<ActionResult<RecipientResponse>> FindRecipient(
		[FromQuery, Required, StringLength(50)] string query, CancellationToken ct)
	{
		return (await service.FindRecipientAsync(query, ct)).ToActionResult(this);
	}

	[HttpGet("me/transactions")]
	public async Task<ActionResult<PagedResponse<TransactionResponse>>> GetTransactions(
		[FromQuery] HistoryQuery query, CancellationToken ct)
	{
		return (await service.GetTransactionsAsync(User.GetUserId(), query, ct)).ToActionResult(this);
	}

	[HttpGet("me/mutations")]
	public async Task<ActionResult<PagedResponse<MutationResponse>>> GetMutations(
		[FromQuery] HistoryQuery query, CancellationToken ct)
	{
		return (await service.GetMutationsAsync(User.GetUserId(), query, ct)).ToActionResult(this);
	}
}
