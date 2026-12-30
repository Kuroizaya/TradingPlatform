namespace TradingPlatform.Models;

public class MarketPrice
{
    public long Id { get; set; }
    public int AssetId { get; set; }
    public decimal Price { get; set; }
    public decimal VariationPercent { get; set; }
    public decimal Volume { get; set; }
    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
}
