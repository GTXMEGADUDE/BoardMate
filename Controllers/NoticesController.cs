using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    // Announcements, house rules and curfew. Everyone can read, the owner and caretaker can post.
    [Authorize]
    public class NoticesController : Controller
    {
        private readonly INoticeService _noticeService;
        private readonly ITenantService _tenantService;
        private readonly INotificationService _notificationService;
        private readonly ISettingService _settingService;
        private readonly IUserService _userService;

        public NoticesController(
            INoticeService noticeService,
            ITenantService tenantService,
            INotificationService notificationService,
            ISettingService settingService,
            IUserService userService)
        {
            _noticeService = noticeService;
            _tenantService = tenantService;
            _notificationService = notificationService;
            _settingService = settingService;
            _userService = userService;
        }

        // READ: Display all notices
        public async Task<IActionResult> Index(string? category)
        {
            ViewBag.Category = category;
            ViewBag.Setting = await _settingService.GetSettingAsync();
            ViewBag.UserNames = await _userService.GetUserNamesAsync();
            return View(await _noticeService.GetNoticesAsync(category));
        }

        // READ: Display one notice
        public async Task<IActionResult> Details(int id)
        {
            var notice = await _noticeService.GetNoticeByIdAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            ViewBag.UserNames = await _userService.GetUserNamesAsync();
            return View(notice);
        }

        // CREATE: Display the form
        [Authorize(Roles = Roles.Staff)]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new NoticeFormViewModel());
        }

        // CREATE: Save the notice and alert the tenants if asked
        [Authorize(Roles = Roles.Staff)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(NoticeFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var notice = new Notice
            {
                Title = model.Title,
                Message = model.Message,
                Category = model.Category,
                IsPinned = model.IsPinned,
                PostedByUserId = User.GetUserId()
            };
            await _noticeService.CreateNoticeAsync(notice);

            int sent = 0;
            if (model.NotifyTenants)
            {
                foreach (var tenant in await _tenantService.GetActiveTenantsAsync())
                {
                    sent += await _notificationService.SendToTenantAsync(tenant,
                        $"Notice: {notice.Title}",
                        notice.Message.Length > 900 ? notice.Message.Substring(0, 900) + "..." : notice.Message,
                        $"/Notices/Details/{notice.Id}");
                }
            }

            TempData["SuccessMessage"] = "The notice was posted." + (model.NotifyTenants ? $" {sent} account(s) were alerted." : "");
            return RedirectToAction(nameof(Index));
        }

        // UPDATE: Display the edit form
        [Authorize(Roles = Roles.Staff)]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var notice = await _noticeService.GetNoticeByIdAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            var model = new NoticeFormViewModel
            {
                Id = notice.Id,
                Title = notice.Title,
                Message = notice.Message,
                Category = notice.Category,
                IsPinned = notice.IsPinned
            };
            return View(model);
        }

        // UPDATE: Save changes
        [Authorize(Roles = Roles.Staff)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, NoticeFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var notice = await _noticeService.GetNoticeByIdAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            notice.Title = model.Title;
            notice.Message = model.Message;
            notice.Category = model.Category;
            notice.IsPinned = model.IsPinned;
            await _noticeService.UpdateNoticeAsync(notice);

            TempData["SuccessMessage"] = "The notice was updated.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: Display confirmation
        [Authorize(Roles = Roles.Staff)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var notice = await _noticeService.GetNoticeByIdAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            return View(notice);
        }

        // DELETE: Remove the notice
        [Authorize(Roles = Roles.Staff)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var notice = await _noticeService.GetNoticeByIdAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            await _noticeService.DeleteNoticeAsync(id);
            TempData["SuccessMessage"] = "The notice was deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
