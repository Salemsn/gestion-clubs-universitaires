using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace club.Models;

public class Evenement
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire")]
    [StringLength(150)]
    public string Titre { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date est obligatoire")]
    public DateTime Date { get; set; }

    [Required(ErrorMessage = "Le lieu est obligatoire")]
    [StringLength(200)]
    public string Lieu { get; set; } = string.Empty;

    [Range(1, 10000, ErrorMessage = "La capacité doit être entre 1 et 10 000")]
    public int CapaciteMax { get; set; }

    // Clé étrangère
    public int ClubId { get; set; }
    [ValidateNever]
    public Club Club { get; set; } = null!;

    // Relations
    [ValidateNever]
    public ICollection<Inscription> Inscriptions { get; set; } = new List<Inscription>();
}
