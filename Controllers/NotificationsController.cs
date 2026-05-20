using club.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using club.Models;

namespace club.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly NotificationService _notifService;
    private readonly UserManager<Utilisateur> _userManager;

    public NotificationsController(NotificationService notifService, UserManager<Utilisateur> userManager)
    {
        _notifService = notifService;
        _userManager  = userManager;
    }

    // GET /Notifications
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        await _notifService.MarquerToutesLuesAsync(userId);
        var notifications = await _notifService.GetToutesAsync(userId);
        return View(notifications);
    }

    // POST /Notifications/MarquerLue/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarquerLue(int id, string? lien)
    {
        await _notifService.MarquerLueAsync(id);
        if (!string.IsNullOrEmpty(lien))
            return Redirect(lien);
        return RedirectToAction(nameof(Index));
    }

    // POST /Notifications/MarquerToutesLues
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarquerToutesLues()
    {
        var userId = _userManager.GetUserId(User)!;
        await _notifService.MarquerToutesLuesAsync(userId);
        TempData["Succes"] = "Toutes les notifications ont été marquées comme lues.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Notifications/Supprimer/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id)
    {
        await _notifService.SupprimerAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
