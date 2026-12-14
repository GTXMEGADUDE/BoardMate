using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class NoticeService : INoticeService
    {
        private readonly AppDbContext _context;
        private readonly INotificationService _notificationService;

        public NoticeService(AppDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        // READ: Pinned notices first, then the newest
        public async Task<List<Notice>> GetNoticesAsync(string? category, int? take = null)
        {
            var query = _context.Notices.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(n => n.Category == category);
            }

            query = query
                .OrderByDescending(n => n.IsPinned)
                .ThenByDescending(n => n.DatePosted);

            if (take.HasValue)
            {
                query = query.Take(take.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<Notice?> GetNoticeByIdAsync(int id)
        {
            return await _context.Notices
                .FirstOrDefaultAsync(n => n.Id == id);
        }

        // CREATE
        public async Task CreateNoticeAsync(Notice notice)
        {
            notice.DatePosted = DateTime.Now;
            _context.Notices.Add(notice);
            await _context.SaveChangesAsync();
        }

        // UPDATE
        public async Task UpdateNoticeAsync(Notice notice)
        {
            notice.UpdatedAt = DateTime.UtcNow;
            _context.Notices.Update(notice);
            await _context.SaveChangesAsync();
        }

        // DELETE
        public async Task DeleteNoticeAsync(int id)
        {
            var notice = await _context.Notices.FindAsync(id);
            if (notice != null)
            {
                _context.Notices.Remove(notice);
                await _context.SaveChangesAsync();

                await _notificationService.ClearLinkAsync($"/Notices/Details/{id}");
            }
        }
    }
}
