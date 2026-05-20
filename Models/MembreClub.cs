namespace club.Models;

public enum StatutDemande { EnAttente = 0, Accepte = 1, Refuse = 2 }

/// <summary>Table de jonction Utilisateur ↔ Club avec système d'approbation</summary>
public class MembreClub
{
    public string UtilisateurId { get; set; } = string.Empty;
    public int ClubId { get; set; }
    public DateTime DateAdhesion { get; set; } = DateTime.Now;

    /// <summary>EnAttente = demande soumise, Accepte = membre, Refuse = refusé par admin</summary>
    public StatutDemande Statut { get; set; } = StatutDemande.EnAttente;

    /// <summary>Message facultatif de l'admin en cas de refus</summary>
    public string? MessageRefus { get; set; }

    public Utilisateur Utilisateur { get; set; } = null!;
    public Club Club { get; set; } = null!;
}
