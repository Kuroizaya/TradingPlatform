using System.ComponentModel.DataAnnotations;

namespace TradingPlatform.Models;

public class Wallet
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public decimal Balance { get; set; }
    [MaxLength(4)] public string Currency { get; set; } = "USDT"; // devise des prix Binance

    public List<WalletTransaction> Transactions { get; set; } = [];
}
