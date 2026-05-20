using club.Data;
using club.Models;
using Microsoft.EntityFrameworkCore;

namespace club.Services;

public class NotificationService
{
    private readonly ApplicationDbContext _context;

    public NotificationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task CreerNotification(string userId, string message, string? lien = null, string? type = null)
    {
        Console.WriteLine("NOTIFICATION CREEE POUR : " + userId + " - " + message);
        return CreerAsync(userId, message, lien, type);
    }

    public async Task CreerAsync(string userId, string message, string? lien = null, string? type = null)
    {
        _context.Notifications.Add(new Notification
        {
            UserId    = userId,
            Message   = message,
            Lien      = lien,
            Type      = type,
            CreatedAt = DateTime.Now
        });
        await _context.SaveChangesAsync();
    }

    public async Task<List<Notification>> GetDernieresAsync(string userId, int count = 5)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<Notification>> GetToutesAsync(string userId)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> GetNonLuesCountAsync(string userId)
    {
        return await _context.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task MarquerLueAsync(int id)
    {
        var notif = await _context.Notifications.FindAsync(id);
        if (notif != null)
        {
            notif.IsRead = true;
            await _context.SaveChangesAsync();
        }
    }

    public async Task MarquerToutesLuesAsync(string userId)
    {
        var nonLues = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();
        nonLues.ForEach(n => n.IsRead = true);
        await _context.SaveChangesAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        var notif = await _context.Notifications.FindAsync(id);
        if (notif != null)
        {
            _context.Notifications.Remove(notif);
            await _context.SaveChangesAsync();
        }
    }
}
