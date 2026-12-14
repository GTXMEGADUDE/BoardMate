using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class BedsController : Controller
    {
        private readonly IBedService _bedService;
        private readonly IRoomService _roomService;
        private readonly ITenantService _tenantService;

        public BedsController(
            IBedService bedService,
            IRoomService roomService,
            ITenantService tenantService)
        {
            _bedService = bedService;
            _roomService = roomService;
            _tenantService = tenantService;
        }

        // READ: Display all beds (optionally of one room or one status)
        public async Task<IActionResult> Index(int? roomId, string? status)
        {
            ViewBag.Rooms = await _roomService.GetRoomsAsync();
            ViewBag.Tenants = await _tenantService.GetAllTenantsAsync();
            ViewBag.RoomId = roomId;
            ViewBag.Status = status;
            if (User.IsInRole(Roles.Owner))
            {
                ViewBag.DeletableIds = await _bedService.GetDeletableBedIdsAsync(roomId);
            }
            return View(await _bedService.GetBedsAsync(roomId, status));
        }

        // READ: Display one bed with its history
        public async Task<IActionResult> Details(int id)
        {
            var bed = await _bedService.GetBedByIdAsync(id);
            if (bed == null)
            {
                return NotFound();
            }

            var tenants = await _tenantService.GetAllTenantsAsync();
            ViewBag.Room = await _roomService.GetRoomByIdAsync(bed.RoomId);
            ViewBag.Tenant = tenants.FirstOrDefault(t => t.BedId == bed.Id &&
                (t.Status == TenantStatus.Active || t.Status == TenantStatus.Reserved));
            ViewBag.History = await _bedService.GetBedHistoryAsync(bed.Id);
            ViewBag.Tenants = tenants;
            return View(bed);
        }

        // CREATE: Display the form
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Create(int? roomId)
        {
            var model = new BedFormViewModel();

            if (roomId != null)
            {
                var room = await _roomService.GetRoomByIdAsync(roomId.Value);
                if (room != null)
                {
                    model.RoomId = room.Id;
                    model.MonthlyRate = room.MonthlyRate;
                    model.BedLabel = "Bed " + (char)('A' + await _bedService.CountBedsInRoomAsync(room.Id));
                }
            }

            await LoadRoomsAsync(model.RoomId);
            return View(model);
        }

        // CREATE: Save the bed
        [Authorize(Roles = Roles.Owner)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BedFormViewModel model)
        {
            await CheckCapacityAsync(model.RoomId);
            await CheckDuplicateLabelAsync(model);

            if (!ModelState.IsValid)
            {
                await LoadRoomsAsync(model.RoomId);
                return View(model);
            }

            var bed = new Bed
            {
                RoomId = model.RoomId,
                BedLabel = model.BedLabel,
                BedType = model.BedType,
                MonthlyRate = model.MonthlyRate
            };

            await _bedService.CreateBedAsync(bed);
            TempData["SuccessMessage"] = $"{await _bedService.GetBedNameAsync(bed.Id)} was added.";
            return RedirectToAction("Details", "Rooms", new { id = bed.RoomId });
        }

        // UPDATE: Display the edit form
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var bed = await _bedService.GetBedByIdAsync(id);
            if (bed == null)
            {
                return NotFound();
            }

            var model = new BedFormViewModel
            {
                Id = bed.Id,
                RoomId = bed.RoomId,
                BedLabel = bed.BedLabel,
                BedType = bed.BedType,
                MonthlyRate = bed.MonthlyRate,
                Status = bed.Status
            };

            await LoadRoomsAsync(bed.RoomId);
            return View(model);
        }

        // UPDATE: Save changes
        [Authorize(Roles = Roles.Owner)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BedFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var bed = await _bedService.GetBedByIdAsync(id);
            if (bed == null)
            {
                return NotFound();
            }

            if (bed.RoomId != model.RoomId)
            {
                if (bed.Status != BedStatus.Available)
                {
                    ModelState.AddModelError("RoomId", "A bed that is reserved or occupied cannot be moved to another room.");
                }

                await CheckCapacityAsync(model.RoomId);
            }

            await CheckDuplicateLabelAsync(model);

            if (!ModelState.IsValid)
            {
                model.Status = bed.Status;
                await LoadRoomsAsync(model.RoomId);
                return View(model);
            }

            bed.RoomId = model.RoomId;
            bed.BedLabel = model.BedLabel.Trim();
            bed.BedType = model.BedType;
            bed.MonthlyRate = model.MonthlyRate;
            await _bedService.UpdateBedAsync(bed);

            TempData["SuccessMessage"] = $"{await _bedService.GetBedNameAsync(bed.Id)} was updated.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: Display confirmation
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var bed = await _bedService.GetBedByIdAsync(id);
            if (bed == null)
            {
                return NotFound();
            }

            ViewBag.Room = await _roomService.GetRoomByIdAsync(bed.RoomId);
            if (!await _bedService.CanDeleteBedAsync(id))
            {
                TempData["ErrorMessage"] = bed.Status switch
                {
                    BedStatus.Occupied => "This bed is occupied. Use the tenant record to transfer or move out the tenant. Assignment history is retained.",
                    BedStatus.Reserved => "This bed is reserved. Manage the reservation in Tenants.",
                    _ => "This bed is linked to a tenant or assignment history and cannot be deleted."
                };
                return RedirectToAction(nameof(Index));
            }
            return View(bed);
        }

        // DELETE: Remove the bed
        [Authorize(Roles = Roles.Owner)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bed = await _bedService.GetBedByIdAsync(id);
            if (bed == null)
            {
                return NotFound();
            }

            int roomId = bed.RoomId;
            string? error = await _bedService.DeleteBedAsync(id);

            if (error != null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "The bed was deleted.";
            return RedirectToAction("Details", "Rooms", new { id = roomId });
        }

        // A room may not have more beds than its capacity (no overcrowding)
        private async Task CheckCapacityAsync(int roomId)
        {
            var room = await _roomService.GetRoomByIdAsync(roomId);

            if (room != null && await _bedService.CountBedsInRoomAsync(room.Id) >= room.Capacity)
            {
                ModelState.AddModelError("RoomId", $"Room {room.RoomNumber} is already at its capacity of {room.Capacity} persons.");
            }
        }

        private async Task CheckDuplicateLabelAsync(BedFormViewModel model)
        {
            if (!string.IsNullOrWhiteSpace(model.BedLabel) &&
                await _bedService.BedLabelExistsAsync(model.RoomId, model.BedLabel, model.Id == 0 ? null : model.Id))
            {
                ModelState.AddModelError("BedLabel", "This room already has a bed with this label.");
            }
        }

        private async Task LoadRoomsAsync(int selectedRoomId)
        {
            var rooms = await _roomService.GetRoomsAsync();
            ViewBag.RoomList = new SelectList(
                rooms.Select(r => new { r.Id, Name = $"Room {r.RoomNumber} ({r.Gender}, {r.Capacity} persons)" }),
                "Id", "Name", selectedRoomId);
        }
    }
}
