using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _context;

        public NotificationService(AppDbContext context)
        {
            _context = context;
        }

        // READ: Newest first
        public async Task<List<Notification>> GetNotificationsAsync(int userId, int? take = null)
        {
            var query = _context.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.DateSent)
                .ThenByDescending(n => n.Id)
                .AsQueryable();

            if (take.HasValue)
            {
                query = query.Take(take.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<Notification?> GetNotificationByIdAsync(int id)
        {
            return await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id);
        }

        public async Task<int> CountUnreadAsync(int userId)
        {
            return await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        // CREATE
        public async Task<int> SendToTenantAsync(
            Tenant tenant,
            string title,
            string message,
            string? link,
            DateTime? dateSent = null)
        {
            int sent = 0;

            if (tenant.UserId != null)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = tenant.UserId.Value,
                    Title = title,
                    Message = message,
                    Link = link,
                    DateSent = dateSent ?? DateTime.Now
                });
                sent++;
            }

            if (tenant.GuardianUserId != null)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = tenant.GuardianUserId.Value,
                    Title = $"{title} ({tenant.FirstName})",
                    Message = $"For {tenant.FullName}: {message}",
                    Link = link,
                    DateSent = dateSent ?? DateTime.Now
                });
                sent++;
            }

            if (sent > 0)
            {
                await _context.SaveChangesAsync();
            }

            return sent;
        }

        // UPDATE
        public async Task MarkReadAsync(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification != null)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllReadAsync(int userId)
        {
            var unread = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in unread)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
        }

        public async Task ClearLinkAsync(string link)
        {
            var linked = await _context.Notifications
                .Where(n => n.Link == link)
                .ToListAsync();

            foreach (var notification in linked)
            {
                notification.Link = null;
            }

            await _context.SaveChangesAsync();
        }

        public async Task MarkOlderThanReadAsync(DateTime date)
        {
            var old = await _context.Notifications
                .Where(n => n.DateSent < date && !n.IsRead)
                .ToListAsync();

            foreach (var notification in old)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
        }
    }
}
