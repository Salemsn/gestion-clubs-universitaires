using club.Data;
using club.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace club.Controllers;

[Authorize]
public class FeedbackController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<Utilisateur> _userManager;

    public FeedbackController(ApplicationDbContext context, UserManager<Utilisateur> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET /Feedback/Envoyer
    public async Task<IActionResult> Envoyer()
    {
        ViewBag.Clubs = new SelectList(await _context.Clubs.OrderBy(c => c.Nom).ToListAsync(), "Id", "Nom");
        ViewBag.Evenements = new SelectList(
            await _context.Evenements.OrderBy(e => e.Date).ToListAsync(), "Id", "Titre");
        return View();
    }

    // POST /Feedback/Envoyer
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Envoyer(Feedback feedback)
    {
        // Assigner UserId et DateEnvoi avant la validation
        var userId = _userManager.GetUserId(User);
        feedback.UserId    = userId!;
        feedback.DateEnvoi = DateTime.Now;

        // Nettoyer les FK inutilisées selon le type
        if (feedback.Type != "evenement") feedback.EvenementId = null;
        if (feedback.Type != "club")      feedback.ClubId      = null;

        if (!ModelState.IsValid)
        {
            ViewBag.Clubs = new SelectList(
                await _context.Clubs.OrderBy(c => c.Nom).ToListAsync(), "Id", "Nom");
            ViewBag.Evenements = new SelectList(
                await _context.Evenements.OrderBy(e => e.Date).ToListAsync(), "Id", "Titre");
            return View(feedback);
        }

        Console.WriteLine("FEEDBACK SAUVEGARDE POUR USER : " + feedback.UserId);

        _context.Feedbacks.Add(feedback);
        await _context.SaveChangesAsync();

        // Notifier tous les admins
        var utilisateur = await _userManager.GetUserAsync(User);
        var apercu = feedback.Message.Substring(0, Math.Min(50, feedback.Message.Length)) + "...";
        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        foreach (var admin in admins)
        {
            _context.Notifications.Add(new Notification
            {
                UserId    = admin.Id,
                Message   = utilisateur!.Prenom + " " + utilisateur.Nom + " a envoyé un feedback : " + apercu,
                IsRead    = false,
                CreatedAt = DateTime.Now,
                Lien      = "/Admin/Feedbacks",
                Type      = "feedback"
            });
        }
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Votre feedback a bien été envoyé. Vous pouvez le suivre ici.";
        return RedirectToAction("MesFeedbacks");
    }

    // GET /Feedback/MesFeedbacks
    public async Task<IActionResult> MesFeedbacks()
    {
        var userId = _userManager.GetUserId(User);
        var feedbacks = await _context.Feedbacks
            .Include(f => f.Evenement)
            .Include(f => f.Club)
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.DateEnvoi)
            .ToListAsync();

        return View(feedbacks);
    }
}
