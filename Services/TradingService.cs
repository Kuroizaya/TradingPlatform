using Microsoft.EntityFrameworkCore;
using TradingPlatform.Data;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class TradingService(IDbContextFactory<ApplicationDbContext> factory, WalletService wallets)
{
    public async Task<List<Order>> GetOrdersAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Orders.AsNoTracking().Include(o => o.Asset)
            .Where(o => o.UserId == userId).OrderByDescending(o => o.Id).Take(10).ToListAsync();
    }

    public async Task<List<Portfolio>> GetPortfolioAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Portfolio.AsNoTracking().Include(p => p.Asset)
            .Where(p => p.UserId == userId && p.Quantity > 0).ToListAsync();
    }

    /// <summary>Exécute un ordre au dernier prix connu : solde, portefeuille et ordre changent ensemble ou pas du tout.</summary>
    public async Task<Order> CreateOrderAsync(int userId, int assetId, OrderType type, decimal quantity)
    {
        if (!Enum.IsDefined(type) || quantity <= 0 || quantity > 1_000_000 || decimal.Round(quantity, 4) != quantity)
            throw new InvalidOperationException("Ordre invalide (quantité positive, quatre décimales au plus).");

        await using var db = await factory.CreateDbContextAsync();
        decimal price = await db.MarketPrices.Where(p => p.AssetId == assetId)
            .OrderByDescending(p => p.CapturedAt).Select(p => (decimal?)p.Price).FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Aucun prix disponible pour cet actif.");
        decimal total = price * quantity;

        await using var tx = await db.Database.BeginTransactionAsync();

        if (type == OrderType.Achat && !await db.Wallets.AnyAsync(w => w.UserId == userId && w.Balance >= total))
            throw new InvalidOperationException("Solde insuffisant.");

        // L'ordre est inséré avant le débit : le trigger trg_VerifierSolde compare le total au solde.
        var order = new Order { UserId = userId, AssetId = assetId, Type = type, Quantity = quantity, Price = price };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        if (type == OrderType.Achat)
        {
            if (await ChangeBalanceAsync(db, userId, -total) == 0)
                throw new InvalidOperationException("Solde insuffisant.");
            if (await ChangeQuantityAsync(db, userId, assetId, quantity) == 0)
            {
                db.Portfolio.Add(new Portfolio { UserId = userId, AssetId = assetId, Quantity = quantity });
                await db.SaveChangesAsync();
            }
        }
        else
        {
            if (await ChangeQuantityAsync(db, userId, assetId, -quantity) == 0)
                throw new InvalidOperationException("Quantité détenue insuffisante.");
            await ChangeBalanceAsync(db, userId, total);
        }

        await tx.CommitAsync();
        await wallets.NotifyAsync(userId);
        return order;
    }

    private static Task<int> ChangeBalanceAsync(ApplicationDbContext db, int userId, decimal delta) =>
        db.Wallets.Where(w => w.UserId == userId && w.Balance + delta >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(w => w.Balance, w => w.Balance + delta));

    private static Task<int> ChangeQuantityAsync(ApplicationDbContext db, int userId, int assetId, decimal delta) =>
        db.Portfolio.Where(p => p.UserId == userId && p.AssetId == assetId && p.Quantity + delta >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Quantity, p => p.Quantity + delta));
}
