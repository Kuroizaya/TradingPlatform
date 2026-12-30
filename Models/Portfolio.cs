namespace TradingPlatform.Models;

/// <summary>Quantité d'un actif détenue par un utilisateur.</summary>
public class Portfolio
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int AssetId { get; set; }
    public decimal Quantity { get; set; }

    public Asset? Asset { get; set; }
}
