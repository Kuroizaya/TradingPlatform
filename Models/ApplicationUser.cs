using System.ComponentModel.DataAnnotations;

namespace TradingPlatform.Models;

public class ApplicationUser
{
    public int Id { get; set; }
    [MaxLength(255)] public string Name { get; set; } = "";
    [MaxLength(255)] public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Wallet? Wallet { get; set; }
}
