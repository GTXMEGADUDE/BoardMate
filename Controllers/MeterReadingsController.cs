using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    // The caretaker records the electric and water meters of each room every month
    [Authorize(Roles = Roles.Staff)]
    public class MeterReadingsController : Controller
    {
        private readonly IMeterReadingService _meterReadingService;
        private readonly IRoomService _roomService;
        private readonly ISettingService _settingService;
        private readonly IBillingService _billingService;
        private readonly IUserService _userService;

        public MeterReadingsController(
            IMeterReadingService meterReadingService,
            IRoomService roomService,
            ISettingService settingService,
            IBillingService billingService,
            IUserService userService)
        {
            _meterReadingService = meterReadingService;
            _roomService = roomService;
            _settingService = settingService;
            _billingService = billingService;
            _userService = userService;
        }

        // READ: Display the readings (optionally of one month)
        public async Task<IActionResult> Index(int? year, int? month)
        {
            ViewBag.Year = year;
            ViewBag.Month = month;
            ViewBag.Rooms = await _roomService.GetRoomsAsync();
            return View(await _meterReadingService.GetReadingsAsync(year, month));
        }

        // READ: Display one reading and how it is shared
        public async Task<IActionResult> Details(int id)
        {
            var reading = await _meterReadingService.GetReadingByIdAsync(id);
            if (reading == null)
            {
                return NotFound();
            }

            var shares = await _billingService.GetReadingSharesAsync(reading);

            ViewBag.Room = await _roomService.GetRoomByIdAsync(reading.RoomId);
            ViewBag.Shares = shares;
            ViewBag.OccupantDays = shares.Sum(r => r.Days);
            ViewBag.RecordedBy = reading.RecordedByUserId == null
                ? "-"
                : (await _userService.GetUserNamesAsync()).GetValueOrDefault(reading.RecordedByUserId.Value, "-");
            return View(reading);
        }

        // CREATE: Display the form. The previous readings are filled in from last month.
        [HttpGet]
        public async Task<IActionResult> Create(int? roomId, int? year, int? month)
        {
            var lastMonth = DateTime.Today.AddMonths(-1);
            var setting = await _settingService.GetSettingAsync();

            var model = new MeterReadingFormViewModel
            {
                RoomId = roomId ?? 0,
                Year = year ?? lastMonth.Year,
                Month = month ?? lastMonth.Month,
                ReadingDate = DateTime.Today,
                ElectricRate = setting.ElectricRate,
                WaterRate = setting.WaterRate
            };

            if (roomId != null)
            {
                var previous = await _meterReadingService.GetLatestBeforeAsync(roomId.Value, model.Year, model.Month);
                if (previous != null)
                {
                    model.ElectricPrevious = previous.ElectricCurrent;
                    model.WaterPrevious = previous.WaterCurrent;
                }
            }

            await LoadListsAsync(model.RoomId);
            return View(model);
        }

        // CREATE: Save the reading
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MeterReadingFormViewModel model)
        {
            await ValidateReadingAsync(model);

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(model.RoomId);
                return View(model);
            }

            var reading = new MeterReading { RecordedByUserId = User.GetUserId() };
            CopyToReading(model, reading);
            await _meterReadingService.CreateReadingAsync(reading);

            var room = await _roomService.GetRoomByIdAsync(reading.RoomId);
            TempData["SuccessMessage"] = $"Meter reading for Room {room?.RoomNumber}, {reading.PeriodName} was saved.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE: Display the edit form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var reading = await _meterReadingService.GetReadingByIdAsync(id);
            if (reading == null)
            {
                return NotFound();
            }

            var model = new MeterReadingFormViewModel
            {
                Id = reading.Id,
                RoomId = reading.RoomId,
                Year = reading.Year,
                Month = reading.Month,
                ReadingDate = reading.ReadingDate,
                ElectricPrevious = reading.ElectricPrevious,
                ElectricCurrent = reading.ElectricCurrent,
                ElectricRate = reading.ElectricRate,
                WaterPrevious = reading.WaterPrevious,
                WaterCurrent = reading.WaterCurrent,
                WaterRate = reading.WaterRate
            };

            await LoadListsAsync(reading.RoomId);
            ViewBag.AlreadyBilled = await IsMonthBilledAsync(reading.Year, reading.Month);
            return View(model);
        }

        // UPDATE: Save changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MeterReadingFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            await ValidateReadingAsync(model);

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(model.RoomId);
                ViewBag.AlreadyBilled = await IsMonthBilledAsync(model.Year, model.Month);
                return View(model);
            }

            var reading = await _meterReadingService.GetReadingByIdAsync(id);
            if (reading == null)
            {
                return NotFound();
            }

            CopyToReading(model, reading);
            await _meterReadingService.UpdateReadingAsync(reading);

            TempData["SuccessMessage"] = "The meter reading was updated.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: Display confirmation
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var reading = await _meterReadingService.GetReadingByIdAsync(id);
            if (reading == null)
            {
                return NotFound();
            }

            var room = await _roomService.GetRoomByIdAsync(reading.RoomId);
            ViewBag.RoomName = "Room " + room?.RoomNumber;
            return View(reading);
        }

        // DELETE: Remove the reading
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var reading = await _meterReadingService.GetReadingByIdAsync(id);
            if (reading == null)
            {
                return NotFound();
            }

            await _meterReadingService.DeleteReadingAsync(id);
            TempData["SuccessMessage"] = "The meter reading was deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateReadingAsync(MeterReadingFormViewModel model)
        {
            if (model.ElectricCurrent < model.ElectricPrevious)
            {
                ModelState.AddModelError("ElectricCurrent", "The current electric reading cannot be lower than the previous reading.");
            }

            if (model.WaterCurrent < model.WaterPrevious)
            {
                ModelState.AddModelError("WaterCurrent", "The current water reading cannot be lower than the previous reading.");
            }

            if (await _meterReadingService.ReadingExistsAsync(model.RoomId, model.Year, model.Month, model.Id == 0 ? null : model.Id))
            {
                ModelState.AddModelError("Month", "This room already has a reading for this month.");
            }
        }

        private async Task<bool> IsMonthBilledAsync(int year, int month)
        {
            var periods = await _billingService.GetBilledPeriodsAsync();
            return periods.Any(p => p.Label == new DateTime(year, month, 1).ToString("MMMM yyyy"));
        }

        private static void CopyToReading(MeterReadingFormViewModel model, MeterReading reading)
        {
            reading.RoomId = model.RoomId;
            reading.Year = model.Year;
            reading.Month = model.Month;
            reading.ReadingDate = model.ReadingDate.Date;
            reading.ElectricPrevious = model.ElectricPrevious;
            reading.ElectricCurrent = model.ElectricCurrent;
            reading.ElectricRate = model.ElectricRate;
            reading.WaterPrevious = model.WaterPrevious;
            reading.WaterCurrent = model.WaterCurrent;
            reading.WaterRate = model.WaterRate;
        }

        private async Task LoadListsAsync(int selectedRoomId)
        {
            var rooms = await _roomService.GetRoomsAsync();
            ViewBag.RoomList = new SelectList(
                rooms.Select(r => new { r.Id, Name = "Room " + r.RoomNumber }),
                "Id", "Name", selectedRoomId);

            ViewBag.MonthList = new SelectList(
                Enumerable.Range(1, 12).Select(m => new { Value = m, Text = new DateTime(2000, m, 1).ToString("MMMM") }),
                "Value", "Text");
        }
    }
}
