using System.Net;
using System.Text.RegularExpressions;

namespace TradingPlatform.Services;

/// <summary>Lit le titre d'une page de la Bourse de Casablanca, comme la version Laravel.</summary>
public class WebScrapingService(HttpClient http)
{
    public async Task<string> GetTitleAsync(string url)
    {
        // Un seul site autorisé : sinon un client pourrait faire appeler n'importe quelle adresse par le serveur.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https"
            || uri.Host != "www.casablanca-bourse.com")
            throw new ArgumentException("Seul https://www.casablanca-bourse.com est autorisé.");

        string html = await http.GetStringAsync(uri);
        var title = Regex.Match(html, "<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return title.Success ? WebUtility.HtmlDecode(title.Groups[1].Value.Trim()) : "Titre introuvable";
    }
}
