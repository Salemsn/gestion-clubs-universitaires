using club.Data;
using club.Models;
using club.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace club.Controllers;

public class ClubsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<Utilisateur> _userManager;
    private readonly NotificationService _notificationService;
    private readonly BadgeService _badgeService;

    public ClubsController(ApplicationDbContext context, UserManager<Utilisateur> userManager,
                           NotificationService notificationService, BadgeService badgeService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
        _badgeService = badgeService;
    }

    // GET /Clubs
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var clubs = await _context.Clubs
            .Include(c => c.Membres)
            .ToListAsync();

        ViewBag.MesClubs = clubs
            .Where(c => c.Membres.Any(m => m.UtilisateurId == userId
                                        && m.Statut == StatutDemande.Accepte))
            .Select(c => c.Id)
            .ToHashSet();

        var feedbacksParClub = await _context.Feedbacks
            .Include(f => f.Utilisateur)
            .Where(f => f.ClubId != null)
            .GroupBy(f => f.ClubId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.ToList());
        ViewBag.FeedbacksParClub = feedbacksParClub;

        return View(clubs);
    }

    // GET /Clubs/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var club = await _context.Clubs
            .Include(c => c.Membres)
                .ThenInclude(m => m.Utilisateur)
            .Include(c => c.Evenements)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (club == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var membership = club.Membres.FirstOrDefault(m => m.UtilisateurId == userId);

        // null = aucune demande, sinon le statut exact
        ViewBag.StatutMembership = membership?.Statut;
        ViewBag.MessageRefus     = membership?.MessageRefus;

        ViewBag.FeedbacksClub = await _context.Feedbacks
            .Include(f => f.Utilisateur)
            .Where(f => f.ClubId == id)
            .OrderByDescending(f => f.DateEnvoi)
            .ToListAsync();

        return View(club);
    }

    // GET /Clubs/Creer — admin uniquement
    [Authorize(Roles = "Admin")]
    public IActionResult Creer() => View();

    // POST /Clubs/Creer
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Creer(Club club)
    {
        if (!ModelState.IsValid) return View(club);
        _context.Clubs.Add(club);
        await _context.SaveChangesAsync();

        var etudiants = await _userManager.GetUsersInRoleAsync("Etudiant");
        foreach (var etudiant in etudiants)
        {
            await _notificationService.CreerNotification(
                etudiant.Id,
                "Nouveau club disponible : " + club.Nom,
                "/Clubs/Details/" + club.Id,
                "club"
            );
        }

        TempData["Succes"] = "Club créé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Clubs/Modifier/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Modifier(int id)
    {
        var club = await _context.Clubs.FindAsync(id);
        if (club == null) return NotFound();
        return View(club);
    }

    // POST /Clubs/Modifier/5
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Modifier(int id, Club club)
    {
        if (id != club.Id) return BadRequest();
        if (!ModelState.IsValid) return View(club);
        _context.Update(club);
        await _context.SaveChangesAsync();
        TempData["Succes"] = "Club modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Clubs/Supprimer/5
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Supprimer(int id)
    {
        var club = await _context.Clubs.FindAsync(id);
        if (club == null) return NotFound();

        // 1. Feedbacks liés au club
        var feedbacks = _context.Feedbacks.Where(f => f.ClubId == id);
        _context.Feedbacks.RemoveRange(feedbacks);

        // 2. Notifications liées au club
        var notifications = _context.Notifications
            .Where(n => n.Lien != null && n.Lien.Contains("/Clubs/Details/" + id));
        _context.Notifications.RemoveRange(notifications);

        // 3. Membres du club
        var membres = _context.MembresClubs.Where(m => m.ClubId == id);
        _context.MembresClubs.RemoveRange(membres);

        // 4. Inscriptions aux événements de ce club
        var evenementIds = _context.Evenements
            .Where(e => e.ClubId == id)
            .Select(e => e.Id)
            .ToList();
        var inscriptions = _context.Inscriptions
            .Where(i => evenementIds.Contains(i.EvenementId));
        _context.Inscriptions.RemoveRange(inscriptions);

        // 5. Événements du club
        var evs = _context.Evenements.Where(e => e.ClubId == id);
        _context.Evenements.RemoveRange(evs);

        // 6. Supprimer le club
        _context.Clubs.Remove(club);
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Club supprimé.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Clubs/Rejoindre/5  ← CORRIGÉ : crée une demande EnAttente
    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Rejoindre(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var existing = await _context.MembresClubs
            .FirstOrDefaultAsync(m => m.ClubId == id && m.UtilisateurId == userId);

        if (existing is null)
        {
            // Nouvelle demande → en attente d'approbation
            _context.MembresClubs.Add(new MembreClub
            {
                ClubId        = id,
                UtilisateurId = userId,
                Statut        = StatutDemande.EnAttente,
                DateAdhesion  = DateTime.Now,
            });
            await _context.SaveChangesAsync();
            TempData["Succes"] = "Votre demande d'adhésion a été envoyée. Un administrateur doit l'approuver.";
        }
        else if (existing.Statut == StatutDemande.Refuse)
        {
            // Re-soumettre après un refus
            existing.Statut       = StatutDemande.EnAttente;
            existing.DateAdhesion = DateTime.Now;
            existing.MessageRefus = null;
            await _context.SaveChangesAsync();
            TempData["Succes"] = "Votre demande a été renvoyée.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Clubs/AccepterDemande — admin uniquement
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> AccepterDemande(int clubId, string userId)
    {
        var membre = await _context.MembresClubs
            .FirstOrDefaultAsync(m => m.ClubId == clubId && m.UtilisateurId == userId);

        if (membre == null) return NotFound();

        membre.Statut = StatutDemande.Accepte;
        await _context.SaveChangesAsync();

        var club = await _context.Clubs.FindAsync(clubId);
        await _notificationService.CreerNotification(
            userId,
            "Votre demande d'adhesion au club " + club!.Nom + " a ete acceptee.",
            "/Clubs/Details/" + clubId,
            "club"
        );

        await _badgeService.VerifierEtAttribuerBadges(userId);

        TempData["Succes"] = "Demande acceptée.";
        return RedirectToAction(nameof(Details), new { id = clubId });
    }

    // POST /Clubs/RefuserDemande — admin uniquement
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> RefuserDemande(int clubId, string userId)
    {
        var membre = await _context.MembresClubs
            .Include(m => m.Club)
            .FirstOrDefaultAsync(m => m.ClubId == clubId && m.UtilisateurId == userId);

        if (membre == null) return NotFound();

        membre.Statut = StatutDemande.Refuse;
        await _context.SaveChangesAsync();

        var notification = new Notification
        {
            UserId    = membre.UtilisateurId,
            Message   = "Votre demande pour rejoindre " + membre.Club.Nom + " a ete refusee",
            IsRead    = false,
            CreatedAt = DateTime.Now,
            Lien      = "/Clubs/Details/" + membre.ClubId,
            Type      = "club"
        };
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Demande refusée.";
        return RedirectToAction(nameof(Details), new { id = clubId });
    }

    // POST /Clubs/Quitter/5
    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Quitter(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var membre = await _context.MembresClubs
            .Include(m => m.Utilisateur)
            .Include(m => m.Club)
            .FirstOrDefaultAsync(m => m.ClubId == id && m.UtilisateurId == userId);

        if (membre != null)
        {
            _context.MembresClubs.Remove(membre);
            await _context.SaveChangesAsync();

            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var adminUser in admins)
            {
                var notification = new Notification
                {
                    UserId    = adminUser.Id,
                    Message   = membre.Utilisateur.Prenom + " " + membre.Utilisateur.Nom + " a quitte le club " + membre.Club.Nom,
                    IsRead    = false,
                    CreatedAt = DateTime.Now,
                    Lien      = "/Clubs/Details/" + id,
                    Type      = "club"
                };
                _context.Notifications.Add(notification);
            }
            await _context.SaveChangesAsync();

            TempData["Succes"] = "Vous avez quitté le club.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
