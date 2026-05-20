using club.Data;
using club.Models;
using club.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace club.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<Utilisateur> _userManager;
    private readonly BadgeService _badgeService;

    public AdminController(ApplicationDbContext context, UserManager<Utilisateur> userManager,
                           BadgeService badgeService)
    {
        _context      = context;
        _userManager  = userManager;
        _badgeService = badgeService;
    }

    // GET /Admin
    public async Task<IActionResult> Index()
    {
        var utilisateurs = await _context.Users
            .Include(u => u.Memberships.Where(m => m.Statut == StatutDemande.Accepte))
                .ThenInclude(m => m.Club)
            .Include(u => u.Inscriptions.Where(i => i.Statut == StatutInscription.Confirmee))
                .ThenInclude(i => i.Evenement)
            .OrderBy(u => u.Nom)
            .ToListAsync();

        ViewBag.Evenements = await _context.Evenements
            .Include(e => e.Club)
            .Include(e => e.Inscriptions)
            .OrderBy(e => e.Date)
            .ToListAsync();

        var badgesParUser = await _context.BadgesUtilisateurs
            .Include(bu => bu.Badge)
            .GroupBy(bu => bu.UserId)
            .ToDictionaryAsync(g => g.Key, g => g.Select(bu => bu.Badge).ToList());
        ViewBag.BadgesParUser = badgesParUser;

        return View(utilisateurs);
    }

    // POST /Admin/Bloquer/{id}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Bloquer(string id)
    {
        var utilisateur = await _userManager.FindByIdAsync(id);
        if (utilisateur == null) return NotFound();

        if (await _userManager.IsInRoleAsync(utilisateur, "Admin"))
        {
            TempData["Erreur"] = "Impossible de bloquer un administrateur.";
            return RedirectToAction(nameof(Index));
        }

        utilisateur.EstBloque = true;
        await _userManager.UpdateAsync(utilisateur);
        TempData["Succes"] = $"{utilisateur.Prenom} {utilisateur.Nom} a été bloqué.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Admin/Debloquer/{id}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Debloquer(string id)
    {
        var utilisateur = await _userManager.FindByIdAsync(id);
        if (utilisateur == null) return NotFound();

        utilisateur.EstBloque = false;
        await _userManager.UpdateAsync(utilisateur);
        TempData["Succes"] = $"{utilisateur.Prenom} {utilisateur.Nom} a été débloqué.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Admin/SupprimerUtilisateur/{id}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerUtilisateur(string id)
    {
        var utilisateur = await _userManager.FindByIdAsync(id);
        if (utilisateur == null) return NotFound();

        if (await _userManager.IsInRoleAsync(utilisateur, "Admin"))
        {
            TempData["Erreur"] = "Impossible de supprimer un administrateur.";
            return RedirectToAction(nameof(Index));
        }

        // 1. Inscriptions aux événements
        var inscriptions = await _context.Inscriptions
            .Where(i => i.UtilisateurId == id)
            .ToListAsync();
        _context.Inscriptions.RemoveRange(inscriptions);

        // 2. Adhésions aux clubs
        var adhesions = await _context.MembresClubs
            .Where(m => m.UtilisateurId == id)
            .ToListAsync();
        _context.MembresClubs.RemoveRange(adhesions);

        await _context.SaveChangesAsync();

        // 3. Compte utilisateur
        var nom = $"{utilisateur.Prenom} {utilisateur.Nom}";
        await _userManager.DeleteAsync(utilisateur);

        TempData["Succes"] = $"Le compte de {nom} a été supprimé.";
        return RedirectToAction(nameof(Index));
    }

    // ── Gestion des demandes d'adhésion ──────────────────────────────────────

    // GET /Admin/GererDemandes
    public async Task<IActionResult> GererDemandes(int? clubId)
    {
        var query = _context.MembresClubs
            .Include(m => m.Utilisateur)
            .Include(m => m.Club)
            .Where(m => m.Statut == StatutDemande.EnAttente)
            .AsQueryable();

        if (clubId.HasValue)
            query = query.Where(m => m.ClubId == clubId.Value);

        var demandes = await query.OrderBy(m => m.DateAdhesion).ToListAsync();
        var clubs    = await _context.Clubs.OrderBy(c => c.Nom).ToListAsync();

        ViewBag.ClubIdFiltre = clubId;
        ViewBag.Clubs        = clubs;
        return View(demandes);
    }

    // POST /Admin/AccepterDemande
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AccepterDemande(string utilisateurId, int clubId, int? clubIdFiltre)
    {
        var demande = await _context.MembresClubs
            .Include(m => m.Club)
            .FirstOrDefaultAsync(m => m.UtilisateurId == utilisateurId && m.ClubId == clubId);

        if (demande != null)
        {
            demande.Statut = StatutDemande.Accepte;
            await _context.SaveChangesAsync();

            _context.Notifications.Add(new Notification
            {
                UserId    = utilisateurId,
                Message   = "Votre demande pour rejoindre " + demande.Club.Nom + " a ete acceptee",
                IsRead    = false,
                CreatedAt = DateTime.Now,
                Lien      = "/Clubs/Details/" + clubId,
                Type      = "club"
            });
            await _context.SaveChangesAsync();

            await _badgeService.VerifierEtAttribuerBadges(utilisateurId);

            TempData["Succes"] = "Demande acceptée.";
        }

        return RedirectToAction(nameof(GererDemandes), new { clubId = clubIdFiltre });
    }

    // GET /Admin/RecalculerBadges
    public async Task<IActionResult> RecalculerBadges()
    {
        var users = await _userManager.GetUsersInRoleAsync("Etudiant");
        foreach (var user in users)
            await _badgeService.VerifierEtAttribuerBadges(user.Id);

        TempData["Succes"] = "Badges recalculés pour tous les membres (" + users.Count + " membres traités).";
        return RedirectToAction(nameof(Index));
    }

    // GET /Admin/Dashboard
    public async Task<IActionResult> Dashboard()
    {
        var maintenant = DateTime.Now;
        var il7Jours   = maintenant.AddDays(-7);

        ViewBag.TotalClubs        = await _context.Clubs.CountAsync();
        ViewBag.TotalMembresActifs = await _context.Users.CountAsync(u => !u.EstBloque);
        ViewBag.TotalEvenements   = await _context.Evenements.CountAsync();
        ViewBag.DemandesEnAttente = await _context.MembresClubs
            .CountAsync(m => m.Statut == StatutDemande.EnAttente);
        ViewBag.TotalParticipations = await _context.Inscriptions
            .CountAsync(i => i.Statut == StatutInscription.Confirmee);
        ViewBag.FeedbacksNonLus = await _context.Feedbacks.CountAsync(f => !f.EstLu);
        ViewBag.MembresBlockes  = await _context.Users.CountAsync(u => u.EstBloque);
        ViewBag.NouvellesInscriptions7Jours = await _context.Inscriptions
            .CountAsync(i => i.DateInscription >= il7Jours);

        // Membres par club (pour graphique)
        ViewBag.ClubsAvecMembres = await _context.Clubs
            .Select(c => new {
                c.Nom,
                NbMembres = c.Membres.Count(m => m.Statut == StatutDemande.Accepte)
            })
            .OrderByDescending(x => x.NbMembres)
            .ToListAsync();

        // Inscrits vs capacité par événement
        ViewBag.EvenementsCapacite = await _context.Evenements
            .Select(e => new {
                e.Titre,
                e.CapaciteMax,
                Inscrits = e.Inscriptions.Count(i => i.Statut == StatutInscription.Confirmee)
            })
            .OrderByDescending(x => x.Inscrits)
            .Take(10)
            .ToListAsync();

        // 5 prochains événements
        ViewBag.ProchainEvenements = await _context.Evenements
            .Include(e => e.Club)
            .Include(e => e.Inscriptions)
            .Where(e => e.Date >= maintenant)
            .OrderBy(e => e.Date)
            .Take(5)
            .ToListAsync();

        // 5 derniers membres inscrits
        ViewBag.DerniersMembres = await _context.Users
            .OrderByDescending(u => u.DateCreation)
            .Take(5)
            .ToListAsync();

        return View();
    }

    // GET /Admin/Feedbacks
    public async Task<IActionResult> Feedbacks()
    {
        var feedbacks = await _context.Feedbacks
            .Include(f => f.Utilisateur)
            .Include(f => f.Evenement)
            .Include(f => f.Club)
            .OrderByDescending(f => f.DateEnvoi)
            .ToListAsync();

        // Marquer tous les non-lus comme lus
        var nonLus = feedbacks.Where(f => !f.EstLu).ToList();
        foreach (var f in nonLus)
            f.EstLu = true;

        if (nonLus.Count > 0)
            await _context.SaveChangesAsync();

        return View(feedbacks);
    }

    // POST /Admin/RefuserDemande
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RefuserDemande(string utilisateurId, int clubId,
                                                     string? messageRefus, int? clubIdFiltre)
    {
        var demande = await _context.MembresClubs
            .Include(m => m.Club)
            .FirstOrDefaultAsync(m => m.UtilisateurId == utilisateurId && m.ClubId == clubId);

        if (demande != null)
        {
            demande.Statut       = StatutDemande.Refuse;
            demande.MessageRefus = messageRefus;
            await _context.SaveChangesAsync();

            _context.Notifications.Add(new Notification
            {
                UserId    = utilisateurId,
                Message   = "Votre demande pour rejoindre " + demande.Club.Nom + " a ete refusee",
                IsRead    = false,
                CreatedAt = DateTime.Now,
                Lien      = "/Clubs/Details/" + clubId,
                Type      = "club"
            });
            await _context.SaveChangesAsync();

            TempData["Succes"] = "Demande refusée.";
        }

        return RedirectToAction(nameof(GererDemandes), new { clubId = clubIdFiltre });
    }
}
