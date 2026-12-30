using System.ComponentModel.DataAnnotations;

namespace TradingPlatform.Models;

public class Asset
{
    public int Id { get; set; }
    [MaxLength(20)] public string Symbol { get; set; } = "";
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(50)] public string Exchange { get; set; } = "";
    public bool IsActive { get; set; } = true;

    public List<MarketPrice> Prices { get; set; } = [];
}
