using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TradingPlatform.Data;
using TradingPlatform.Hubs;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class WalletService(IDbContextFactory<ApplicationDbContext> factory, IHubContext<WalletHub> hub)
{
    public async Task<Wallet> GetAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Wallets.AsNoTracking()
            .Include(w => w.Transactions.OrderByDescending(t => t.CreatedAt))
            .SingleAsync(w => w.UserId == userId);
    }

    public Task DepositAsync(int userId, decimal amount) => MoveAsync(userId, amount, TransactionType.Depot);

    public Task WithdrawAsync(int userId, decimal amount) => MoveAsync(userId, amount, TransactionType.Retrait);

    public Task NotifyAsync(int userId) =>
        hub.Clients.Group(WalletHub.Group(userId)).SendAsync("WalletUpdated");

    private async Task MoveAsync(int userId, decimal amount, TransactionType type)
    {
        if (amount <= 0 || amount > 1_000_000 || decimal.Round(amount, 2) != amount)
            throw new InvalidOperationException("Montant invalide (entre 0,01 et 1 000 000, deux décimales).");

        decimal delta = type == TransactionType.Depot ? amount : -amount;
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync();

        // Contrôle et mise à jour en une seule requête : deux retraits simultanés ne peuvent pas dépasser le solde.
        int updated = await db.Wallets.Where(w => w.UserId == userId && w.Balance + delta >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(w => w.Balance, w => w.Balance + delta));
        if (updated == 0) throw new InvalidOperationException("Solde insuffisant.");

        int walletId = await db.Wallets.Where(w => w.UserId == userId).Select(w => w.Id).SingleAsync();
        db.WalletTransactions.Add(new WalletTransaction { WalletId = walletId, Type = type, Amount = amount });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await NotifyAsync(userId);
    }
}
