using club.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace club.Data;

public class ApplicationDbContext : IdentityDbContext<Utilisateur>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Club> Clubs { get; set; }
    public DbSet<Evenement> Evenements { get; set; }
    public DbSet<MembreClub> MembresClubs { get; set; }
    public DbSet<Inscription> Inscriptions { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<Feedback> Feedbacks { get; set; }
    public DbSet<Badge> Badges { get; set; }
    public DbSet<BadgeUtilisateur> BadgesUtilisateurs { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Indispensable pour Identity

        // Clé composite pour MembreClub
        builder.Entity<MembreClub>()
            .HasKey(mc => new { mc.UtilisateurId, mc.ClubId });

        builder.Entity<MembreClub>()
            .HasOne(mc => mc.Utilisateur)
            .WithMany(u => u.Memberships)
            .HasForeignKey(mc => mc.UtilisateurId);

        builder.Entity<MembreClub>()
            .HasOne(mc => mc.Club)
            .WithMany(c => c.Membres)
            .HasForeignKey(mc => mc.ClubId);

        builder.Entity<Inscription>()
            .HasOne(i => i.Utilisateur)
            .WithMany(u => u.Inscriptions)
            .HasForeignKey(i => i.UtilisateurId);

        builder.Entity<Inscription>()
            .HasOne(i => i.Evenement)
            .WithMany(e => e.Inscriptions)
            .HasForeignKey(i => i.EvenementId);

        builder.Entity<Notification>()
            .HasOne(n => n.Utilisateur)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId);

        builder.Entity<Feedback>()
            .HasOne(f => f.Utilisateur)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Feedback>()
            .HasOne(f => f.Evenement)
            .WithMany()
            .HasForeignKey(f => f.EvenementId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<Feedback>()
            .HasOne(f => f.Club)
            .WithMany()
            .HasForeignKey(f => f.ClubId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<BadgeUtilisateur>()
            .HasOne(bu => bu.Utilisateur)
            .WithMany()
            .HasForeignKey(bu => bu.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BadgeUtilisateur>()
            .HasOne(bu => bu.Badge)
            .WithMany(b => b.BadgesUtilisateurs)
            .HasForeignKey(bu => bu.BadgeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
