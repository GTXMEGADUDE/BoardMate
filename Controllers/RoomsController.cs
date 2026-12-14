using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class RoomsController : Controller
    {
        private readonly IRoomService _roomService;
        private readonly IBedService _bedService;
        private readonly IRoomPlanService _roomPlanService;
        private readonly IMeterReadingService _meterReadingService;
        private readonly IUserService _userService;

        public RoomsController(
            IRoomService roomService,
            IBedService bedService,
            IRoomPlanService roomPlanService,
            IMeterReadingService meterReadingService,
            IUserService userService)
        {
            _roomService = roomService;
            _bedService = bedService;
            _roomPlanService = roomPlanService;
            _meterReadingService = meterReadingService;
            _userService = userService;
        }

        // READ: Display all rooms
        public async Task<IActionResult> Index()
        {
            ViewBag.Beds = await _bedService.GetBedsAsync(null, null);
            ViewBag.PlanRoomIds = (await _roomPlanService.GetPlansAsync()).Select(p => p.RoomId).ToList();
            return View(await _roomService.GetRoomsAsync());
        }

        // READ: Room map. Shows every bed as available, reserved or occupied.
        public async Task<IActionResult> Map()
        {
            return View(await _roomService.GetRoomMapAsync());
        }

        // READ: Display one room with its beds and its room plan
        public async Task<IActionResult> Details(int id)
        {
            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            var map = await _roomService.GetRoomMapAsync();
            var item = map.First(r => r.Room.Id == id);
            ViewBag.Item = item;
            ViewBag.PlanUpdatedBy = item.Plan?.UpdatedByUserId == null
                ? "-"
                : (await _userService.GetUserNamesAsync()).GetValueOrDefault(item.Plan.UpdatedByUserId.Value, "-");
            ViewBag.Readings = await _meterReadingService.GetReadingsByRoomAsync(id, 6);
            return View(room);
        }

        // CREATE: Display the form
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new RoomFormViewModel());
        }

        // CREATE: Save the room (and its beds if asked)
        [Authorize(Roles = Roles.Owner)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoomFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _roomService.RoomNumberExistsAsync(model.RoomNumber))
            {
                ModelState.AddModelError("RoomNumber", "This room number already exists.");
                return View(model);
            }

            var room = new Room();
            CopyToRoom(model, room);
            await _roomService.CreateRoomAsync(room, model.CreateBeds);

            TempData["SuccessMessage"] = $"Room {room.RoomNumber} was added." +
                (model.CreateBeds ? $" {room.Capacity} beds were created." : "");
            return RedirectToAction(nameof(Details), new { id = room.Id });
        }

        // UPDATE: Display the edit form
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            var model = new RoomFormViewModel
            {
                Id = room.Id,
                RoomNumber = room.RoomNumber,
                Floor = room.Floor,
                RoomType = room.RoomType,
                Gender = room.Gender,
                Capacity = room.Capacity,
                MonthlyRate = room.MonthlyRate,
                WifiIncluded = room.WifiIncluded,
                WaterIncluded = room.WaterIncluded,
                ElectricityIncluded = room.ElectricityIncluded,
                OtherInclusions = room.OtherInclusions,
                Description = room.Description
            };
            return View(model);
        }

        // UPDATE: Save changes
        [Authorize(Roles = Roles.Owner)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RoomFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            string? genderError = await _roomService.CheckGenderChangeAsync(id, model.Gender);
            if (genderError != null)
            {
                ModelState.AddModelError("Gender", genderError);
            }

            int bedCount = await _bedService.CountBedsInRoomAsync(id);
            if (model.Capacity < bedCount)
            {
                ModelState.AddModelError("Capacity", $"This room already has {bedCount} beds. Remove beds first before lowering the capacity.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            if (await _roomService.RoomNumberExistsAsync(model.RoomNumber, id))
            {
                ModelState.AddModelError("RoomNumber", "This room number already exists.");
                return View(model);
            }

            CopyToRoom(model, room);
            await _roomService.UpdateRoomAsync(room);

            TempData["SuccessMessage"] = $"Room {room.RoomNumber} was updated.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: Display confirmation
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            ViewBag.BedCount = await _bedService.CountBedsInRoomAsync(id);
            return View(room);
        }

        // DELETE: Remove the room
        [Authorize(Roles = Roles.Owner)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            string? error = await _roomService.DeleteRoomAsync(id);
            if (error != null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Delete), new { id });
            }

            TempData["SuccessMessage"] = $"Room {room.RoomNumber} was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Only the fields on the form are copied to the room
        private static void CopyToRoom(RoomFormViewModel model, Room room)
        {
            room.RoomNumber = model.RoomNumber.Trim();
            room.Floor = model.Floor;
            room.RoomType = model.RoomType;
            room.Gender = model.Gender;
            room.Capacity = model.Capacity;
            room.MonthlyRate = model.MonthlyRate;
            room.WifiIncluded = model.WifiIncluded;
            room.WaterIncluded = model.WaterIncluded;
            room.ElectricityIncluded = model.ElectricityIncluded;
            room.OtherInclusions = model.OtherInclusions;
            room.Description = model.Description;
        }
    }
}
