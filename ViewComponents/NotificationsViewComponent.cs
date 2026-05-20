using club.Models;
using club.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace club.ViewComponents;

public class NotificationsViewComponent : ViewComponent
{
    private readonly NotificationService _notifService;
    private readonly UserManager<Utilisateur> _userManager;

    public NotificationsViewComponent(NotificationService notifService, UserManager<Utilisateur> userManager)
    {
        _notifService = notifService;
        _userManager  = userManager;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!UserClaimsPrincipal.Identity?.IsAuthenticated ?? true)
            return Content(string.Empty);

        var userId = _userManager.GetUserId(UserClaimsPrincipal);
        if (userId == null) return Content(string.Empty);

        var nonLues      = await _notifService.GetNonLuesCountAsync(userId);
        var dernieres    = await _notifService.GetDernieresAsync(userId, 5);

        ViewBag.NonLuesCount = nonLues;
        return View(dernieres);
    }
}
