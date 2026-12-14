using BoardMate.Models;

namespace BoardMate.Services
{
    public interface INoticeService
    {
        Task<List<Notice>> GetNoticesAsync(string? category, int? take = null);
        Task<Notice?> GetNoticeByIdAsync(int id);
        Task CreateNoticeAsync(Notice notice);
        Task UpdateNoticeAsync(Notice notice);
        Task DeleteNoticeAsync(int id);
    }
}
