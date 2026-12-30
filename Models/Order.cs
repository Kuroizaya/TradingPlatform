namespace TradingPlatform.Models;

public enum OrderType { Achat, Vente }

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int AssetId { get; set; }
    public OrderType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Asset? Asset { get; set; }
}
