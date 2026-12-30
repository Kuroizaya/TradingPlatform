using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using TradingPlatform.Components;
using TradingPlatform.Data;
using TradingPlatform.Hubs;
using TradingPlatform.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();

builder.Services.AddDbContextFactory<ApplicationDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        // Les API répondent 401 au lieu de rediriger vers la page de connexion.
        o.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api")) context.Response.StatusCode = 401;
            else context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddHttpClient<MarketDataService>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Binance:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<WebScrapingService>(c =>
    c.DefaultRequestHeaders.UserAgent.ParseAdd("TradingPlatform/1.0"));
builder.Services.AddScoped<WalletService>();
builder.Services.AddScoped<TradingService>();
builder.Services.AddHostedService<BourseBackgroundService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();
app.MapHub<MarketHub>("/hubs/market");
app.MapHub<WalletHub>("/hubs/wallet");

app.MapPost("/logout", async (HttpContext context, IAntiforgery antiforgery) =>
{
    if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest();
    await context.SignOutAsync();
    return Results.LocalRedirect("/");
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
