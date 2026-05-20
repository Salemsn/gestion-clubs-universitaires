using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace club.Models;

public class Feedback
{
    public int Id { get; set; }

    [ValidateNever]
    public string UserId { get; set; } = string.Empty;

    public int? EvenementId { get; set; }

    public int? ClubId { get; set; }

    [Required(ErrorMessage = "Le message est obligatoire")]
    [StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5")]
    public int Note { get; set; } = 5;

    public DateTime DateEnvoi { get; set; } = DateTime.Now;

    public bool EstLu { get; set; } = false;

    [Required]
    public string Type { get; set; } = "general"; // "evenement", "club", "general"

    [ValidateNever]
    public Utilisateur Utilisateur { get; set; } = null!;

    [ValidateNever]
    public Evenement? Evenement { get; set; }

    [ValidateNever]
    public Club? Club { get; set; }
}
