using club.Data;
using club.Models;
using club.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ─── Services ───────────────────────────────────────────────────────────────

// Base de données SQL Server LocalDB
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Identity avec cookies
builder.Services.AddIdentity<Utilisateur, IdentityRole>(options =>
{
    // Règles mot de passe assouplies pour le développement
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Redirection vers /Account/Connexion si non authentifié
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Connexion";
    options.LogoutPath = "/Account/Deconnexion";
    options.AccessDeniedPath = "/Account/Connexion";
});

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<QRCodeService>();
builder.Services.AddScoped<BadgeService>();

// ─── Pipeline HTTP ───────────────────────────────────────────────────────────

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Authentication avant Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ─── Initialisation des rôles et compte admin ───────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await InitialiserRolesEtAdmin(services);
    await InitialiserBadges(services);
}

app.Run();

static async Task InitialiserBadges(IServiceProvider services)
{
    var context = services.GetRequiredService<club.Data.ApplicationDbContext>();
    if (!context.Badges.Any())
    {
        context.Badges.AddRange(
            new club.Models.Badge { Nom = "Débutant",    Description = "Membre d'au moins 1 club",         Icone = "bi-star",          Couleur = "secondary", Type = "club",      SeuilMinimum = 1 },
            new club.Models.Badge { Nom = "Explorateur", Description = "Membre d'au moins 2 clubs",        Icone = "bi-star-fill",     Couleur = "info",      Type = "club",      SeuilMinimum = 2 },
            new club.Models.Badge { Nom = "Super Membre",Description = "Membre d'au moins 3 clubs",        Icone = "bi-trophy",        Couleur = "warning",   Type = "club",      SeuilMinimum = 3 },
            new club.Models.Badge { Nom = "Élite",       Description = "Membre d'au moins 5 clubs",        Icone = "bi-trophy-fill",   Couleur = "danger",    Type = "club",      SeuilMinimum = 5 },
            new club.Models.Badge { Nom = "Participant",  Description = "Inscrit à au moins 1 événement",  Icone = "bi-calendar-check",  Couleur = "secondary", Type = "evenement", SeuilMinimum = 1 },
            new club.Models.Badge { Nom = "Actif",        Description = "Inscrit à au moins 2 événements", Icone = "bi-calendar2-check", Couleur = "info",      Type = "evenement", SeuilMinimum = 2 },
            new club.Models.Badge { Nom = "Assidu",       Description = "Inscrit à au moins 3 événements", Icone = "bi-award",           Couleur = "warning",   Type = "evenement", SeuilMinimum = 3 },
            new club.Models.Badge { Nom = "Champion",     Description = "Inscrit à au moins 5 événements", Icone = "bi-award-fill",      Couleur = "danger",    Type = "evenement", SeuilMinimum = 5 }
        );
        await context.SaveChangesAsync();
    }
}

static async Task InitialiserRolesEtAdmin(IServiceProvider services)
{
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<Utilisateur>>();

    // Créer les rôles s'ils n'existent pas
    foreach (var role in new[] { "Admin", "Etudiant" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Créer un compte administrateur par défaut
    const string adminEmail = "admin@club.fr";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new Utilisateur
        {
            UserName = adminEmail,
            Email = adminEmail,
            Nom = "Administrateur",
            Prenom = "Super",
            EmailConfirmed = true
        };

        var resultat = await userManager.CreateAsync(admin, "Admin123!");
        if (resultat.Succeeded)
            await userManager.AddToRoleAsync(admin, "Admin");
    }
}
