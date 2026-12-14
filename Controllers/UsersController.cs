using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    [Authorize(Roles = Roles.Owner)]
    public class UsersController : Controller
    {
        private readonly IUserService _userService;
        private readonly ITenantService _tenantService;

        public UsersController(IUserService userService, ITenantService tenantService)
        {
            _userService = userService;
            _tenantService = tenantService;
        }

        // READ: Display all user accounts
        public async Task<IActionResult> Index(string? role)
        {
            ViewBag.Role = role;
            return View(await _userService.GetUsersAsync(role));
        }

        // READ: Display one user account
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var tenants = await _tenantService.GetAllTenantsAsync();
            ViewBag.LinkedTenants = tenants.Where(t => t.UserId == id || t.GuardianUserId == id).ToList();
            return View(user);
        }

        // CREATE: Display the form
        [HttpGet]
        public IActionResult Create()
        {
            return View(new UserFormViewModel());
        }

        // CREATE: Save the user
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError("Password", "Password is required.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _userService.UsernameExistsAsync(model.Username))
            {
                ModelState.AddModelError("Username", "This username is already taken.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName,
                Username = model.Username,
                Role = model.Role,
                Email = model.Email,
                ContactNumber = model.ContactNumber,
                IsActive = model.IsActive
            };

            await _userService.CreateUserAsync(user, model.Password!);
            TempData["SuccessMessage"] = $"Account '{user.Username}' was created.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE: Display the edit form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var model = new UserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Role = user.Role,
                Email = user.Email,
                ContactNumber = user.ContactNumber,
                IsActive = user.IsActive
            };
            return View(model);
        }

        // UPDATE: Save changes (the password changes only when a new one is typed)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UserFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (model.Id == User.GetUserId() && (model.Role != Roles.Owner || !model.IsActive))
            {
                ModelState.AddModelError(string.Empty, "You cannot remove your own Owner role or deactivate yourself.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (await _userService.UsernameExistsAsync(model.Username, id))
            {
                ModelState.AddModelError("Username", "This username is already taken.");
                return View(model);
            }

            user.FullName = model.FullName;
            user.Username = model.Username.Trim();
            user.Role = model.Role;
            user.Email = model.Email;
            user.ContactNumber = model.ContactNumber;
            user.IsActive = model.IsActive;
            await _userService.UpdateUserAsync(user);

            if (!string.IsNullOrEmpty(model.Password))
            {
                await _userService.SetPasswordAsync(user.Id, model.Password);
            }

            TempData["SuccessMessage"] = $"Account '{user.Username}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: Display confirmation
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // DELETE: Remove the user
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (user.Id == User.GetUserId())
            {
                TempData["ErrorMessage"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            string username = user.Username;
            string? error = await _userService.DeleteUserAsync(id);
            if (error != null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = $"Account '{username}' was deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
