namespace club.Models;

public class Inscription
{
    public int Id { get; set; }
    public string UtilisateurId { get; set; } = string.Empty;
    public int EvenementId { get; set; }
    public string Statut { get; set; } = StatutInscription.Confirmee;
    public DateTime DateInscription { get; set; } = DateTime.Now;

    public string? CodeQR { get; set; }
    public string? QRCodeImage { get; set; }

    public Utilisateur Utilisateur { get; set; } = null!;
    public Evenement Evenement { get; set; } = null!;
}

public static class StatutInscription
{
    public const string Confirmee = "Confirmée";
    public const string ListeAttente = "Liste d'attente";
    public const string Annulee = "Annulée";
}
