using System;

namespace KodaEWallet.Application.DTOs;

public sealed class PagedResponse<T>
{
	public int Page { get; init; }
	public int PageSize { get; init; }
	public int TotalCount { get; init; }
	public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
	public List<T> Items { get; init; } = [];
}