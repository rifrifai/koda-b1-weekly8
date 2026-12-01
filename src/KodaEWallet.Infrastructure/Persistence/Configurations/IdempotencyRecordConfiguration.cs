using System;
using KodaEWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KodaEWallet.Infrastructure.Persistence.Configurations;

public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
	public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
	{
		builder.ToTable("IdempotencyRecords");

		builder.Property(x => x.Endpoint).HasMaxLength(160);
		builder.Property(x => x.IdempotencyKey).HasMaxLength(100);
		builder.Property(x => x.RequestHash).HasMaxLength(64).IsUnicode(false);
		builder.Property(x => x.ResponseBody).HasColumnType("nvarchar(max)");

		builder.HasIndex(x => new { x.UserId, x.Endpoint, x.IdempotencyKey }).IsUnique();
		builder.HasIndex(x => x.ExpiresAtUtc);
	}
}
