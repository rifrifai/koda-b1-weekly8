using System;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
	: IdentityDbContext<AppUser, IdentityRole<long>, long>(options)
{
	public DbSet<Wallet> Wallets => Set<Wallet>();
	public DbSet<Transaction> Transactions => Set<Transaction>();
	public DbSet<WalletMutation> WalletMutations => Set<WalletMutation>();
	public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
	public DbSet<TopUpRequest> TopUpRequests => Set<TopUpRequest>();
	public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
	public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
	}
}