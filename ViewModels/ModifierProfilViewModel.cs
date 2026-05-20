using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace club.ViewModels;

public class ModifierProfilViewModel
{
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le prénom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Numéro de téléphone invalide.")]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [StringLength(200, ErrorMessage = "L'adresse ne peut pas dépasser 200 caractères.")]
    [Display(Name = "Adresse")]
    public string? Adresse { get; set; }

    /// <summary>Fichier image uploadé (null = pas de changement)</summary>
    [Display(Name = "Photo de profil")]
    public IFormFile? PhotoFichier { get; set; }

    /// <summary>Nom du fichier actuel (pour affichage)</summary>
    public string? PhotoActuelle { get; set; }

    // ── Changement de mot de passe (optionnel) ────────────────────────────

    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe actuel")]
    public string? AncienMotDePasse { get; set; }

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string? NouveauMotDePasse { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Confirmer le nouveau mot de passe")]
    [Compare(nameof(NouveauMotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string? ConfirmationNouveauMotDePasse { get; set; }
}
