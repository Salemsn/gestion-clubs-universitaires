using System.ComponentModel.DataAnnotations;

namespace club.Models;

public class Club
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public DateTime DateCreation { get; set; } = DateTime.Now;

    // Relations
    public ICollection<MembreClub> Membres { get; set; } = new List<MembreClub>();
    public ICollection<Evenement> Evenements { get; set; } = new List<Evenement>();
}
