using club.Data;
using club.Models;
using Microsoft.EntityFrameworkCore;

namespace club.Services;

public class BadgeService
{
    private readonly ApplicationDbContext _context;

    public BadgeService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task VerifierEtAttribuerBadges(string userId)
    {
        var nbClubs = await _context.MembresClubs
            .CountAsync(m => m.UtilisateurId == userId && m.Statut == StatutDemande.Accepte);

        var nbEvenements = await _context.Inscriptions
            .CountAsync(i => i.UtilisateurId == userId && i.Statut == StatutInscription.Confirmee);

        var badgesExistants = await _context.BadgesUtilisateurs
            .Where(b => b.UserId == userId)
            .Select(b => b.BadgeId)
            .ToListAsync();

        var tousLesBadges = await _context.Badges.ToListAsync();

        foreach (var badge in tousLesBadges)
        {
            if (badgesExistants.Contains(badge.Id)) continue;

            var obtenu = badge.Type switch
            {
                "club"      => nbClubs >= badge.SeuilMinimum,
                "evenement" => nbEvenements >= badge.SeuilMinimum,
                _           => false
            };

            if (!obtenu) continue;

            _context.BadgesUtilisateurs.Add(new BadgeUtilisateur
            {
                UserId        = userId,
                BadgeId       = badge.Id,
                DateObtention = DateTime.Now
            });

            _context.Notifications.Add(new Notification
            {
                UserId    = userId,
                Message   = "Félicitations ! Vous avez obtenu le badge : " + badge.Nom,
                IsRead    = false,
                CreatedAt = DateTime.Now,
                Lien      = "/Account/MonProfil",
                Type      = "badge"
            });
        }

        await _context.SaveChangesAsync();
    }
}
