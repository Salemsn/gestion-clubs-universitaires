using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace club.Models;

public class BadgeUtilisateur
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int BadgeId { get; set; }

    public DateTime DateObtention { get; set; } = DateTime.Now;

    [ValidateNever]
    public Utilisateur Utilisateur { get; set; } = null!;

    [ValidateNever]
    public Badge Badge { get; set; } = null!;
}
