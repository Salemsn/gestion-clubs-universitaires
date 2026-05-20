using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace club.Models;

public class Notification
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? Lien { get; set; }
    public string? Type { get; set; } // "evenement", "club", "systeme"

    [ValidateNever]
    public Utilisateur Utilisateur { get; set; } = null!;
}
