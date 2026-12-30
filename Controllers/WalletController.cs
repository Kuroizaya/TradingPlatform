using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingPlatform.Services;

namespace TradingPlatform.Controllers;

public record AmountRequest(decimal Amount);

[ApiController, Authorize, Route("api/wallet")]
public class WalletController(WalletService wallets) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await wallets.GetAsync(UserId));

    [HttpPost("deposit")]
    public Task<IActionResult> Deposit(AmountRequest r) => Run(() => wallets.DepositAsync(UserId, r.Amount));

    [HttpPost("withdraw")]
    public Task<IActionResult> Withdraw(AmountRequest r) => Run(() => wallets.WithdrawAsync(UserId, r.Amount));

    private async Task<IActionResult> Run(Func<Task> action)
    {
        try { await action(); return await Get(); }
        catch (InvalidOperationException e) { return BadRequest(e.Message); }
    }
}
