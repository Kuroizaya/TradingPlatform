using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingPlatform.Models;
using TradingPlatform.Services;

namespace TradingPlatform.Controllers;

public record OrderRequest(int AssetId, OrderType Type, decimal Quantity);

[ApiController, Authorize, Route("api/trading/orders")]
public class TradingController(TradingService trading) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List() => Ok(await trading.GetOrdersAsync(UserId));

    [HttpPost]
    public async Task<IActionResult> Create(OrderRequest r)
    {
        try { return Ok(await trading.CreateOrderAsync(UserId, r.AssetId, r.Type, r.Quantity)); }
        catch (InvalidOperationException e) { return BadRequest(e.Message); }
    }
}
