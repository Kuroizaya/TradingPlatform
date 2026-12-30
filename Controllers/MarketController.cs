using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingPlatform.Services;

namespace TradingPlatform.Controllers;

[ApiController, Route("api/market")]
public class MarketController(MarketDataService market, WebScrapingService scraper) : ControllerBase
{
    [HttpGet("assets")]
    public async Task<IActionResult> Assets() => Ok(await market.GetAssetsAsync());

    [HttpGet("klines")]
    public async Task<IActionResult> Klines(string symbol, string interval, int limit = 200)
    {
        try { return Ok(await market.GetKlinesAsync(symbol, interval, limit)); }
        catch (ArgumentException e) { return BadRequest(e.Message); }
        catch (HttpRequestException) { return StatusCode(503, "Binance est inaccessible."); }
    }

    [Authorize, HttpPost("scrape")]
    public async Task<IActionResult> Scrape(string url)
    {
        try { return Ok(new { title = await scraper.GetTitleAsync(url) }); }
        catch (ArgumentException e) { return BadRequest(e.Message); }
        catch (HttpRequestException) { return StatusCode(503, "Site inaccessible."); }
    }
}
