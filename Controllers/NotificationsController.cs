using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Services;

namespace BoardMate.Controllers
{
    // Personal alerts: new bills, payments received, overdue reminders and notices
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        // READ: Display my notifications
        public async Task<IActionResult> Index()
        {
            return View(await _notificationService.GetNotificationsAsync(User.GetUserId()));
        }

        // Marks the notification as read and opens its page
        public async Task<IActionResult> Open(int id)
        {
            var notification = await _notificationService.GetNotificationByIdAsync(id);

            if (notification == null || notification.UserId != User.GetUserId())
            {
                return NotFound();
            }

            await _notificationService.MarkReadAsync(id);

            if (!string.IsNullOrEmpty(notification.Link) && Url.IsLocalUrl(notification.Link))
            {
                return Redirect(notification.Link);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            await _notificationService.MarkAllReadAsync(User.GetUserId());
            return RedirectToAction(nameof(Index));
        }
    }
}
