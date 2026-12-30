using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.SignalR;

namespace TradingPlatform.Hubs;

/// <summary>Envoie "WalletUpdated" uniquement au propriétaire du portefeuille.</summary>
public class WalletHub(IDataProtectionProvider protection) : Hub
{
    public static string Group(int userId) => $"wallet-{userId}";

    public static ITimeLimitedDataProtector Protector(IDataProtectionProvider p) =>
        p.CreateProtector("WalletHub").ToTimeLimitedDataProtector();

    // Le jeton signé par le serveur prouve l'identité : un client ne peut pas suivre le portefeuille d'un autre.
    public async Task Join(string token)
    {
        int userId = int.Parse(Protector(protection).Unprotect(token));
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(userId));
    }
}
