using Microsoft.EntityFrameworkCore;
using TradingPlatform.Models;

namespace TradingPlatform.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<MarketPrice> MarketPrices => Set<MarketPrice>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Portfolio> Portfolio => Set<Portfolio>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(24, 8);
        builder.Properties<OrderType>().HaveConversion<string>().HaveMaxLength(10);
        builder.Properties<TransactionType>().HaveConversion<string>().HaveMaxLength(10);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>().HasIndex(u => u.Email).IsUnique();
        builder.Entity<ApplicationUser>().HasOne(u => u.Wallet).WithOne().HasForeignKey<Wallet>(w => w.UserId);
        builder.Entity<Asset>().HasIndex(a => a.Symbol).IsUnique();
        builder.Entity<MarketPrice>().HasIndex(p => new { p.AssetId, p.CapturedAt });

        // Supprimer un portefeuille supprime ses transactions (ON DELETE CASCADE, question 4).
        builder.Entity<Wallet>().HasMany(w => w.Transactions).WithOne()
            .HasForeignKey(t => t.WalletId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Wallet>().ToTable(t => t.HasCheckConstraint("CK_Wallets_Balance", "[Balance] >= 0"));

        // La table a un trigger (Database/ObjetsSQL.sql) : EF Core doit le savoir.
        builder.Entity<Order>().ToTable(t => t.HasTrigger("trg_VerifierSolde"));
        builder.Entity<Order>().HasOne<ApplicationUser>().WithMany().HasForeignKey(o => o.UserId);

        builder.Entity<Portfolio>().HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId);
        builder.Entity<Portfolio>().HasIndex(p => new { p.UserId, p.AssetId }).IsUnique();

        builder.Entity<Asset>().HasData(
            new Asset { Id = 1, Symbol = "BTCUSDT", Name = "Bitcoin", Exchange = "Binance" },
            new Asset { Id = 2, Symbol = "ETHUSDT", Name = "Ethereum", Exchange = "Binance" },
            new Asset { Id = 3, Symbol = "BNBUSDT", Name = "BNB", Exchange = "Binance" },
            new Asset { Id = 4, Symbol = "SOLUSDT", Name = "Solana", Exchange = "Binance" });
    }
}
