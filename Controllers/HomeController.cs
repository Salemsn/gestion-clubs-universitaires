using club.Data;
using club.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace club.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<Utilisateur> _userManager;

    public HomeController(ApplicationDbContext context, UserManager<Utilisateur> userManager)
    {
        _context     = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalClubs         = await _context.Clubs.CountAsync();
        ViewBag.TotalMembres       = await _userManager.Users.CountAsync();
        ViewBag.TotalEvenements    = await _context.Evenements.CountAsync();
        ViewBag.TotalParticipations = await _context.Inscriptions
            .CountAsync(i => i.Statut == StatutInscription.Confirmee);

        ViewBag.ProchainEvenements = await _context.Evenements
            .Include(e => e.Club)
            .Where(e => e.Date >= DateTime.Now)
            .OrderBy(e => e.Date)
            .Take(3)
            .ToListAsync();

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
