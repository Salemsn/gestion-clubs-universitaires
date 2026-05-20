using club.Data;
using club.Models;
using club.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace club.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<Utilisateur> _userManager;
    private readonly SignInManager<Utilisateur> _signInManager;
    private readonly IWebHostEnvironment _env;
    private readonly ApplicationDbContext _context;

    public AccountController(UserManager<Utilisateur> userManager,
                             SignInManager<Utilisateur> signInManager,
                             IWebHostEnvironment env,
                             ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _env = env;
        _context = context;
    }

    // GET /Account/Inscription
    [HttpGet]
    public IActionResult Inscription() => View();

    // POST /Account/Inscription
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inscription(InscriptionViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var utilisateur = new Utilisateur
        {
            UserName = vm.Email,
            Email = vm.Email,
            Nom = vm.Nom,
            Prenom = vm.Prenom
        };

        var resultat = await _userManager.CreateAsync(utilisateur, vm.MotDePasse);

        if (resultat.Succeeded)
        {
            // Attribuer le rôle Etudiant par défaut
            await _userManager.AddToRoleAsync(utilisateur, "Etudiant");
            await _signInManager.SignInAsync(utilisateur, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        // Afficher les erreurs Identity en français
        foreach (var erreur in resultat.Errors)
            ModelState.AddModelError(string.Empty, TraduireErreurIdentity(erreur.Code));

        return View(vm);
    }

    // GET /Account/Connexion
    [HttpGet]
    public IActionResult Connexion(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST /Account/Connexion
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Connexion(ConnexionViewModel vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var resultat = await _signInManager.PasswordSignInAsync(
            vm.Email, vm.MotDePasse, vm.SeSouvenirDeMoi, lockoutOnFailure: false);

        if (resultat.Succeeded)
        {
            // Vérifier si l'utilisateur est bloqué après connexion
            var utilisateur = await _userManager.FindByEmailAsync(vm.Email);
            if (utilisateur != null && utilisateur.EstBloque)
            {
                await _signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Votre compte a été bloqué. Contactez un administrateur.");
                return View(vm);
            }

            return LocalRedirect(returnUrl ?? "/");
        }

        ModelState.AddModelError(string.Empty, "Email ou mot de passe incorrect.");
        return View(vm);
    }

    // POST /Account/Deconnexion
    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Deconnexion()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // GET /Account/MonProfil
    [HttpGet, Authorize]
    public async Task<IActionResult> MonProfil()
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return NotFound();

        var vm = new ModifierProfilViewModel
        {
            Prenom        = utilisateur.Prenom,
            Nom           = utilisateur.Nom,
            Telephone     = utilisateur.Telephone,
            Adresse       = utilisateur.Adresse,
            PhotoActuelle = utilisateur.PhotoProfil,
        };

        ViewBag.MesBadges = await _context.BadgesUtilisateurs
            .Include(bu => bu.Badge)
            .Where(bu => bu.UserId == utilisateur.Id)
            .OrderBy(bu => bu.DateObtention)
            .ToListAsync();

        return View(vm);
    }

    // POST /Account/MonProfil
    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> MonProfil(ModifierProfilViewModel vm)
    {
        // Enlever les validations mot de passe si les champs sont vides
        if (string.IsNullOrEmpty(vm.AncienMotDePasse) &&
            string.IsNullOrEmpty(vm.NouveauMotDePasse) &&
            string.IsNullOrEmpty(vm.ConfirmationNouveauMotDePasse))
        {
            ModelState.Remove(nameof(vm.AncienMotDePasse));
            ModelState.Remove(nameof(vm.NouveauMotDePasse));
            ModelState.Remove(nameof(vm.ConfirmationNouveauMotDePasse));
        }

        if (!ModelState.IsValid) return View(vm);

        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return NotFound();

        // ── Informations personnelles ────────────────────────────────────
        utilisateur.Prenom    = vm.Prenom.Trim();
        utilisateur.Nom       = vm.Nom.Trim();
        utilisateur.Telephone = vm.Telephone?.Trim();
        utilisateur.Adresse   = vm.Adresse?.Trim();

        // ── Photo de profil ──────────────────────────────────────────────
        if (vm.PhotoFichier != null && vm.PhotoFichier.Length > 0)
        {
            var extensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(vm.PhotoFichier.FileName).ToLowerInvariant();

            if (!extensions.Contains(ext))
            {
                ModelState.AddModelError(nameof(vm.PhotoFichier),
                    "Format non supporté. Utilisez JPG, PNG ou WebP.");
                vm.PhotoActuelle = utilisateur.PhotoProfil;
                return View(vm);
            }

            if (vm.PhotoFichier.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(vm.PhotoFichier),
                    "La photo ne doit pas dépasser 5 Mo.");
                vm.PhotoActuelle = utilisateur.PhotoProfil;
                return View(vm);
            }

            // Supprimer l'ancienne photo
            if (!string.IsNullOrEmpty(utilisateur.PhotoProfil))
            {
                var ancienChemin = Path.Combine(_env.WebRootPath, "images", "profils",
                                               utilisateur.PhotoProfil);
                if (System.IO.File.Exists(ancienChemin))
                    System.IO.File.Delete(ancienChemin);
            }

            // Sauvegarder la nouvelle
            var nomFichier = $"{utilisateur.Id}{ext}";
            var dossier    = Path.Combine(_env.WebRootPath, "images", "profils");
            var chemin     = Path.Combine(dossier, nomFichier);

            await using var stream = new FileStream(chemin, FileMode.Create);
            await vm.PhotoFichier.CopyToAsync(stream);

            utilisateur.PhotoProfil = nomFichier;
        }

        var resultProfil = await _userManager.UpdateAsync(utilisateur);
        if (!resultProfil.Succeeded)
        {
            foreach (var e in resultProfil.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            vm.PhotoActuelle = utilisateur.PhotoProfil;
            return View(vm);
        }

        // ── Changement de mot de passe (optionnel) ───────────────────────
        if (!string.IsNullOrEmpty(vm.NouveauMotDePasse))
        {
            if (string.IsNullOrEmpty(vm.AncienMotDePasse))
            {
                ModelState.AddModelError(nameof(vm.AncienMotDePasse),
                    "Veuillez saisir votre mot de passe actuel.");
                vm.PhotoActuelle = utilisateur.PhotoProfil;
                return View(vm);
            }

            var resultMdp = await _userManager.ChangePasswordAsync(
                utilisateur, vm.AncienMotDePasse, vm.NouveauMotDePasse);

            if (!resultMdp.Succeeded)
            {
                foreach (var e in resultMdp.Errors)
                    ModelState.AddModelError(string.Empty, TraduireErreurIdentity(e.Code));
                vm.PhotoActuelle = utilisateur.PhotoProfil;
                return View(vm);
            }

            // Rafraîchir le cookie après changement de mot de passe
            await _signInManager.RefreshSignInAsync(utilisateur);
            TempData["Succes"] = "Profil et mot de passe mis à jour avec succès.";
        }
        else
        {
            TempData["Succes"] = "Profil mis à jour avec succès.";
        }

        return RedirectToAction(nameof(MonProfil));
    }

    // Traduction des codes d'erreur Identity les plus courants
    private static string TraduireErreurIdentity(string code) => code switch
    {
        "DuplicateEmail" => "Cet email est déjà utilisé.",
        "DuplicateUserName" => "Ce nom d'utilisateur est déjà pris.",
        "PasswordTooShort" => "Le mot de passe doit contenir au moins 6 caractères.",
        "PasswordRequiresNonAlphanumeric" => "Le mot de passe doit contenir au moins un caractère spécial.",
        "PasswordRequiresDigit" => "Le mot de passe doit contenir au moins un chiffre.",
        "PasswordRequiresUpper" => "Le mot de passe doit contenir au moins une majuscule.",
        _ => "Une erreur est survenue lors de l'inscription."
    };
}
