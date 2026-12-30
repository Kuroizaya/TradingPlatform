using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TradingPlatform.Data;
using TradingPlatform.Hubs;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public record AssetPrice(int AssetId, string Symbol, string Name, decimal? Price, decimal VariationPercent);
public record Candle(DateTime Time, decimal Open, decimal High, decimal Low, decimal Close);

public class MarketDataService(
    HttpClient http, IDbContextFactory<ApplicationDbContext> factory, IHubContext<MarketHub> hub)
{
    public static readonly string[] Intervals = ["1m", "5m", "15m", "1h", "4h", "1d"];

    /// <summary>Actifs actifs avec leur dernier prix enregistré.</summary>
    public async Task<List<AssetPrice>> GetAssetsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var rows = await db.Assets.Where(a => a.IsActive).OrderBy(a => a.Id)
            .Select(a => new { Asset = a, Last = a.Prices.OrderByDescending(p => p.CapturedAt).FirstOrDefault() })
            .ToListAsync();
        return rows.Select(r => new AssetPrice(
            r.Asset.Id, r.Asset.Symbol, r.Asset.Name, r.Last?.Price, r.Last?.VariationPercent ?? 0)).ToList();
    }

    /// <summary>Lit les prix Binance, les enregistre, puis prévient les clients SignalR.</summary>
    public async Task SyncAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        foreach (var asset in await db.Assets.Where(a => a.IsActive && a.Exchange == "Binance").ToListAsync(ct))
        {
            var ticker = await http.GetFromJsonAsync<JsonElement>($"/api/v3/ticker/24hr?symbol={asset.Symbol}", ct);
            var price = new MarketPrice
            {
                AssetId = asset.Id,
                Price = Number(ticker.GetProperty("lastPrice")),
                VariationPercent = Number(ticker.GetProperty("priceChangePercent")),
                Volume = Number(ticker.GetProperty("volume"))
            };
            db.MarketPrices.Add(price);
            await db.SaveChangesAsync(ct);
            await hub.Clients.All.SendAsync("PriceUpdated",
                new AssetPrice(asset.Id, asset.Symbol, asset.Name, price.Price, price.VariationPercent), ct);
        }
    }

    public async Task<List<Candle>> GetKlinesAsync(string symbol, string interval, int limit = 60)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (!Intervals.Contains(interval) || !await db.Assets.AnyAsync(a => a.Symbol == symbol))
            throw new ArgumentException("Symbole ou intervalle inconnu.");

        var rows = await http.GetFromJsonAsync<JsonElement[][]>(
            $"/api/v3/klines?symbol={symbol}&interval={interval}&limit={Math.Clamp(limit, 1, 1000)}");
        return rows!.Select(k => new Candle(
            DateTimeOffset.FromUnixTimeMilliseconds(k[0].GetInt64()).UtcDateTime,
            Number(k[1]), Number(k[2]), Number(k[3]), Number(k[4]))).ToList();
    }

    private static decimal Number(JsonElement e) => decimal.Parse(e.GetString()!, CultureInfo.InvariantCulture);
}
