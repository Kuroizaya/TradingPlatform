namespace TradingPlatform.Services;

/// <summary>Synchronise les prix chaque minute (remplace le scheduler Laravel).</summary>
public class BourseBackgroundService(IServiceScopeFactory scopes, ILogger<BourseBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<MarketDataService>().SyncAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Synchronisation des prix impossible, nouvel essai dans une minute.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
