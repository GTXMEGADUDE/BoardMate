using BoardMate.Models;

namespace BoardMate.Services
{
    public interface INotificationService
    {
        Task<List<Notification>> GetNotificationsAsync(int userId, int? take = null);
        Task<Notification?> GetNotificationByIdAsync(int id);
        Task<int> CountUnreadAsync(int userId);

        // Sends the same alert to the tenant and to the parent/guardian (if they have accounts).
        // Returns how many accounts received it.
        Task<int> SendToTenantAsync(
            Tenant tenant,
            string title,
            string message,
            string? link,
            DateTime? dateSent = null);

        Task MarkReadAsync(int id);
        Task MarkAllReadAsync(int userId);
        Task MarkOlderThanReadAsync(DateTime date);

        // Removes the link from notifications that point to a record that was deleted
        Task ClearLinkAsync(string link);
    }
}
