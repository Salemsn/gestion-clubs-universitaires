using club.Data;
using club.Models;
using club.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace club.Controllers;

public class EvenementsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<Utilisateur> _userManager;
    private readonly NotificationService _notificationService;
    private readonly QRCodeService _qrCodeService;
    private readonly BadgeService _badgeService;

    public EvenementsController(ApplicationDbContext context, UserManager<Utilisateur> userManager,
                                NotificationService notificationService, QRCodeService qrCodeService,
                                BadgeService badgeService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
        _qrCodeService = qrCodeService;
        _badgeService = badgeService;
    }

    // GET /Evenements — liste de tous les événements
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var evenements = await _context.Evenements
            .Include(e => e.Club)
            .Include(e => e.Inscriptions)
            .OrderBy(e => e.Date)
            .ToListAsync();

        ViewBag.MesInscriptions = evenements
            .Where(e => userId != null && e.Inscriptions.Any(i => i.UtilisateurId == userId && i.Statut != StatutInscription.Annulee))
            .ToDictionary(
                e => e.Id,
                e => e.Inscriptions.First(i => i.UtilisateurId == userId!).Statut
            );

        var feedbacksParEvenement = await _context.Feedbacks
            .Include(f => f.Utilisateur)
            .Where(f => f.EvenementId != null)
            .GroupBy(f => f.EvenementId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.ToList());
        ViewBag.FeedbacksParEvenement = feedbacksParEvenement;

        return View(evenements);
    }

    // GET /Evenements/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var evenement = await _context.Evenements
            .Include(e => e.Club)
            .Include(e => e.Inscriptions)
                .ThenInclude(i => i.Utilisateur)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evenement == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var monInscription = evenement.Inscriptions
            .FirstOrDefault(i => i.UtilisateurId == userId && i.Statut != StatutInscription.Annulee);

        ViewBag.MonStatut = monInscription?.Statut;
        ViewBag.PlacesRestantes = Math.Max(0,
            evenement.CapaciteMax - evenement.Inscriptions.Count(i => i.Statut == StatutInscription.Confirmee));

        ViewBag.FeedbacksEvenement = await _context.Feedbacks
            .Include(f => f.Utilisateur)
            .Where(f => f.EvenementId == id)
            .OrderByDescending(f => f.DateEnvoi)
            .ToListAsync();

        return View(evenement);
    }

    // GET /Evenements/Creer — admin uniquement
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Creer()
    {
        ViewBag.Clubs = new SelectList(await _context.Clubs.ToListAsync(), "Id", "Nom");
        return View();
    }

    // POST /Evenements/Creer
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Creer(Evenement evenement)
    {
        var erreurs = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();

        if (!ModelState.IsValid)
        {
            ViewBag.Clubs = new SelectList(await _context.Clubs.ToListAsync(), "Id", "Nom");
            return View(evenement);
        }

        _context.Evenements.Add(evenement);
        await _context.SaveChangesAsync();

        var etudiants = await _userManager.GetUsersInRoleAsync("Etudiant");
        foreach (var etudiant in etudiants)
        {
            await _notificationService.CreerNotification(
                etudiant.Id,
                "Nouvel evenement disponible : " + evenement.Titre + " le " + evenement.Date.ToString("dd/MM/yyyy"),
                "/Evenements/Details/" + evenement.Id,
                "evenement"
            );
        }

        TempData["Succes"] = "Événement créé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Evenements/Modifier/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Modifier(int id)
    {
        var evenement = await _context.Evenements.FindAsync(id);
        if (evenement == null) return NotFound();

        ViewBag.Clubs = new SelectList(await _context.Clubs.ToListAsync(), "Id", "Nom", evenement.ClubId);
        return View(evenement);
    }

    // POST /Evenements/Modifier/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Modifier(int id, Evenement evenement)
    {
        if (id != evenement.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            ViewBag.Clubs = new SelectList(await _context.Clubs.ToListAsync(), "Id", "Nom", evenement.ClubId);
            return View(evenement);
        }

        _context.Update(evenement);
        await _context.SaveChangesAsync();

        var inscrits = await _context.Inscriptions
            .Where(p => p.EvenementId == id && p.Statut == StatutInscription.Confirmee)
            .Select(p => p.UtilisateurId)
            .ToListAsync();

        foreach (var userId in inscrits)
        {
            await _notificationService.CreerAsync(
                userId,
                "L'événement " + evenement.Titre + " a été modifié par l'administrateur",
                "/Evenements/Details/" + id,
                "evenement"
            );
        }

        TempData["Succes"] = "Événement modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Evenements/Supprimer/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Supprimer(int id)
    {
        var evenement = await _context.Evenements.FindAsync(id);
        if (evenement == null) return NotFound();

        _context.Evenements.Remove(evenement);
        await _context.SaveChangesAsync();
        TempData["Succes"] = "Événement supprimé.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Evenements/SInscrire/5 — utilisateur connecté
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SInscrire(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var evenement = await _context.Evenements
            .Include(e => e.Inscriptions)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evenement == null) return NotFound();

        // Vérifier si déjà inscrit (non annulé)
        var dejaInscrit = evenement.Inscriptions
            .Any(i => i.UtilisateurId == userId && i.Statut != StatutInscription.Annulee);

        if (dejaInscrit)
        {
            TempData["Erreur"] = "Vous êtes déjà inscrit à cet événement.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Places confirmées → déterminer le statut
        var inscritsConfirmes = evenement.Inscriptions.Count(i => i.Statut == StatutInscription.Confirmee);
        var statut = inscritsConfirmes < evenement.CapaciteMax
            ? StatutInscription.Confirmee
            : StatutInscription.ListeAttente;

        var codeQR = Guid.NewGuid().ToString("N").ToUpper();
        var contenuQR = $"EVENEMENT:{id}|MEMBRE:{userId}|CODE:{codeQR}";
        var imageQR = _qrCodeService.GenererQRCode(contenuQR);

        _context.Inscriptions.Add(new Inscription
        {
            UtilisateurId = userId,
            EvenementId = id,
            Statut = statut,
            CodeQR = codeQR,
            QRCodeImage = imageQR
        });

        await _context.SaveChangesAsync();

        if (statut == StatutInscription.Confirmee)
            await _badgeService.VerifierEtAttribuerBadges(userId);

        TempData["Succes"] = statut == StatutInscription.Confirmee
            ? "Inscription confirmée !"
            : "Places complètes — vous êtes sur la liste d'attente.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /Evenements/MonQRCode/5 — affiche le QR code de l'utilisateur pour un événement
    [Authorize]
    public async Task<IActionResult> MonQRCode(int evenementId)
    {
        var userId = _userManager.GetUserId(User)!;

        var inscription = await _context.Inscriptions
            .Include(i => i.Evenement)
                .ThenInclude(e => e.Club)
            .Include(i => i.Utilisateur)
            .FirstOrDefaultAsync(i => i.EvenementId == evenementId
                                   && i.UtilisateurId == userId
                                   && i.Statut == StatutInscription.Confirmee);

        if (inscription == null)
        {
            TempData["Erreur"] = "Vous n'avez pas d'inscription confirmée pour cet événement.";
            return RedirectToAction(nameof(Details), new { id = evenementId });
        }

        // Générer le QR code si absent (inscriptions antérieures à la fonctionnalité)
        if (string.IsNullOrEmpty(inscription.QRCodeImage))
        {
            inscription.CodeQR ??= Guid.NewGuid().ToString("N").ToUpper();
            var contenuQR = $"EVENEMENT:{evenementId}|MEMBRE:{userId}|CODE:{inscription.CodeQR}";
            inscription.QRCodeImage = _qrCodeService.GenererQRCode(contenuQR);
            await _context.SaveChangesAsync();
        }

        return View(inscription);
    }

    // POST /Evenements/Annuler/5 — utilisateur connecté
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Annuler(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var inscription = await _context.Inscriptions
            .FirstOrDefaultAsync(i => i.EvenementId == id
                                   && i.UtilisateurId == userId
                                   && i.Statut != StatutInscription.Annulee);

        if (inscription == null)
        {
            TempData["Erreur"] = "Vous n'êtes pas inscrit à cet événement.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var etaitConfirmee = inscription.Statut == StatutInscription.Confirmee;
        inscription.Statut = StatutInscription.Annulee;
        await _context.SaveChangesAsync();

        // Si place confirmée libérée → promouvoir le premier en liste d'attente
        if (etaitConfirmee)
        {
            var premierEnAttente = await _context.Inscriptions
                .Where(i => i.EvenementId == id && i.Statut == StatutInscription.ListeAttente)
                .OrderBy(i => i.DateInscription)
                .FirstOrDefaultAsync();

            if (premierEnAttente != null)
            {
                premierEnAttente.Statut = StatutInscription.Confirmee;
                await _context.SaveChangesAsync();

                var evenement = await _context.Evenements.FindAsync(id);
                _context.Notifications.Add(new Notification
                {
                    UserId    = premierEnAttente.UtilisateurId,
                    Message   = "Une place s est liberee ! Vous etes maintenant inscrit a l evenement " + evenement!.Titre,
                    IsRead    = false,
                    CreatedAt = DateTime.Now,
                    Lien      = "/Evenements/Details/" + id,
                    Type      = "evenement"
                });
                await _context.SaveChangesAsync();
            }
        }

        TempData["Succes"] = "Votre inscription a été annulée.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
