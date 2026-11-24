using System;

namespace KodaEWallet.Application.DTOs.Wallets;

public class RecipientResponse
{
	public string OwnerName { get; init; } = "";
	public string UserName { get; init; } = "";
	public string WalletNumber { get; init; } = "";
}