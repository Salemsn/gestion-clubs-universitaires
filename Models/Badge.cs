using System.ComponentModel.DataAnnotations;

namespace club.Models;

public class Badge
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [StringLength(100)]
    public string Icone { get; set; } = "bi-award";

    [StringLength(50)]
    public string Couleur { get; set; } = "secondary";

    [Required]
    public string Type { get; set; } = "general"; // "club", "evenement", "general"

    public int SeuilMinimum { get; set; } = 1;

    public ICollection<BadgeUtilisateur> BadgesUtilisateurs { get; set; } = new List<BadgeUtilisateur>();
}
