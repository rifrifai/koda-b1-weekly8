using System;
using KodaEWallet.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KodaEWallet.Infrastructure.Persistence.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
	public void Configure(EntityTypeBuilder<AppUser> builder)
	{
		builder.ToTable("AspNetUsers", t =>
			t.HasCheckConstraint("CK_AspNetUsers_Status", "[Status] IN ('ACTIVE','SUSPENDED')"));

		builder.Property(x => x.FullName).HasMaxLength(100);
		builder.Property(x => x.Status).HasMaxLength(20).IsUnicode(false);

		builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UX_AspNetUsers_Email");
		builder.HasIndex(x => x.PhoneNumber).IsUnique().HasDatabaseName("UX_AspNetUsers_PhoneNumber");
	}
}
