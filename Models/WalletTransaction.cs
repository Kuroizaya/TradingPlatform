namespace TradingPlatform.Models;

public enum TransactionType { Depot, Retrait }

public class WalletTransaction
{
    public int Id { get; set; }
    public int WalletId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
