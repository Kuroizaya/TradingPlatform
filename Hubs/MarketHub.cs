using Microsoft.AspNetCore.SignalR;

namespace TradingPlatform.Hubs;

/// <summary>Diffuse "PriceUpdated" à tous les clients (remplace le canal Laravel "market.prices").</summary>
public class MarketHub : Hub;
