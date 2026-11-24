using System;
using System.ComponentModel.DataAnnotations;

namespace KodaEWallet.Application.DTOs.Users;

public class UserListQuery
{
	[StringLength(100)]
	public string? Search { get; init; }

	[RegularExpression("^(ACTIVE|SUSPENDED)$", ErrorMessage = "Status harus ACTIVE atau SUSPENDED")]
	public string? Status { get; init; }

	[Range(1, int.MaxValue, ErrorMessage = "Page minimal 1")]
	public int Page { get; init; } = 1;

	[Range(1, 100, ErrorMessage = "PageSize 1-100")]
	public int PageSize { get; init; } = 10;
}
