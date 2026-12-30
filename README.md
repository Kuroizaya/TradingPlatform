# TradingPlatform : Laravel vers ASP.NET Core, Blazor et SignalR

Migration du projet [HatimOA/TradingPlatform](https://github.com/HatimOA/TradingPlatform).

| Laravel | .NET |
|---|---|
| Vues Blade | `Components/Pages/*.razor` |
| Contrôleurs PHP | `Controllers/*.cs` |
| Eloquent et migrations | Entity Framework Core |
| Reverb / Echo (WebSockets) | SignalR (`Hubs/`) |
| Scheduler `market:sync-binance` | `BourseBackgroundService` |

Différences avec Laravel : les dépôts et retraits virtuels sont activés, les ordres sont exécutés
tout de suite au dernier prix connu (ils restaient « pending »), et le solde est en USDT comme les prix Binance.
Aucun argent réel n'est utilisé.

## Lancer

1. Vérifier la chaîne de connexion dans `appsettings.json` (LocalDB par défaut).
2. `dotnet tool install --global dotnet-ef --version 8.*` (une seule fois)
3. `dotnet ef database update` crée TradingPlatformDB et ses tables.
4. Exécuter `Database/ObjetsSQL.sql` dans SQL Server.
5. `dotnet run`, puis ouvrir http://localhost:5080
