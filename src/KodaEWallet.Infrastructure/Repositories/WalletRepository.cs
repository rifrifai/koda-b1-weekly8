using System;
using KodaEWallet.Application.DTOs.Wallets;
using KodaEWallet.Application.Repositories;
using KodaEWallet.Domain.Entities;
using KodaEWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KodaEWallet.Infrastructure.Repositories;

public sealed class WalletRepository(AppDbContext db) : IWalletRepository
{
    public void Add(Wallet wallet) => db.Wallets.Add(wallet);

    public Task<Wallet?> GetByNumberAsync(string walletNumber, CancellationToken ct) =>
        db.Wallets.FirstOrDefaultAsync(w => w.WalletNumber == walletNumber, ct);

    public Task<Wallet?> GetByUserIdAsync(long userId, CancellationToken ct) =>
        db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);

    public Task<long?> GetIdByUserIdAsync(long userId, CancellationToken ct) =>
        db.Wallets.Where(w => w.UserId == userId).Select(w => (long?)w.Id).FirstOrDefaultAsync(ct);

    public Task<WalletResponse?> GetInfoAsync(long userId, CancellationToken ct) =>
        (from w in db.Wallets.AsNoTracking()
        join u in db.Users on w.UserId equals u.Id
        where w.UserId == userId
        select new WalletResponse
        {
            UserId = w.UserId,
            OwnerName = u.FullName,
            WalletNumber = w.WalletNumber,
            Balance = w.Balance,
            Status = w.Status
        }).FirstOrDefaultAsync(ct);

    public Task<RecipientResponse?> GetRecipientAsync(string query, CancellationToken ct) =>
        (from w in db.Wallets.AsNoTracking()
        join u in db.Users on w.UserId equals u.Id
        where u.UserName == query || w.WalletNumber == query
        select new RecipientResponse
        {
            OwnerName = u.FullName,
            UserName = u.UserName ?? "",
            WalletNumber = w.WalletNumber
        }).FirstOrDefaultAsync(ct);
}
