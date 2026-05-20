using Microsoft.AspNetCore.Identity;

namespace club.Models;

/// <summary>Utilisateur de l'application — étend IdentityUser pour ajouter Nom, Prénom et statut</summary>
public class Utilisateur : IdentityUser
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public bool EstBloque { get; set; } = false;
    public DateTime DateCreation { get; set; } = DateTime.Now;

    public string? Telephone { get; set; }
    public string? Adresse { get; set; }
    /// <summary>Nom du fichier image stocké dans wwwroot/images/profils/</summary>
    public string? PhotoProfil { get; set; }

    // Relations
    public ICollection<MembreClub> Memberships { get; set; } = new List<MembreClub>();
    public ICollection<Inscription> Inscriptions { get; set; } = new List<Inscription>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
