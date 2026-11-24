using System;
using System.ComponentModel.DataAnnotations;

namespace KodaEWallet.Application.DTOs.Users;

public class UpdateUserStatusRequest
{
	[Required(ErrorMessage = "Status wajib diisi")]
	[RegularExpression("^(ACTIVE|SUSPENDED)$", ErrorMessage = "Status harus ACTIVE atau SUSPENDED")]
	public string Status { get; init; } = "";
}
