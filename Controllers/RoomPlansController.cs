using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    // The owner draws the room plan: walls, doors, beds, niches, cabinets and more
    [Authorize(Roles = Roles.Owner)]
    public class RoomPlansController : Controller
    {
        private readonly IRoomPlanService _roomPlanService;
        private readonly IRoomService _roomService;

        public RoomPlansController(IRoomPlanService roomPlanService, IRoomService roomService)
        {
            _roomPlanService = roomPlanService;
            _roomService = roomService;
        }

        // UPDATE: Display the designer. The id is the room id.
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            var plan = await _roomPlanService.GetPlanByRoomIdAsync(id);
            var model = new RoomPlanFormViewModel { RoomId = id };

            if (plan != null)
            {
                model.WidthCm = plan.WidthCm;
                model.LengthCm = plan.LengthCm;
                model.ShapesJson = plan.ShapesJson;
            }
            else
            {
                // a starting size based on the number of persons
                model.WidthCm = room.Capacity <= 2 ? 350 : 400;
                model.LengthCm = room.Capacity <= 2 ? 400 : (room.Capacity <= 4 ? 500 : 600);
            }

            ViewBag.IsNew = plan == null;
            ViewBag.Room = room;
            ViewBag.BedsJson = await _roomPlanService.GetDesignerBedsJsonAsync(id);
            return View(model);
        }

        // UPDATE: Save the drawing
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(RoomPlanFormViewModel model)
        {
            var room = await _roomService.GetRoomByIdAsync(model.RoomId);
            if (room == null)
            {
                return NotFound();
            }

            if (model.WidthCm < 100 || model.WidthCm > 3000 || model.LengthCm < 100 || model.LengthCm > 3000)
            {
                ModelState.AddModelError(string.Empty, "The room size must be between 100 cm and 3000 cm.");
            }

            if (!IsValidShapes(model.ShapesJson))
            {
                ModelState.AddModelError(string.Empty, "The drawing could not be read. Please try again.");
            }
            else
            {
                // Linked beds must be beds of this room
                string? linkError = await _roomPlanService.CheckBedLinksAsync(model.RoomId, model.ShapesJson);
                if (linkError != null)
                {
                    ModelState.AddModelError(string.Empty, linkError);
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.IsNew = false;
                ViewBag.Room = room;
                ViewBag.BedsJson = await _roomPlanService.GetDesignerBedsJsonAsync(model.RoomId);
                return View(model);
            }

            var plan = new RoomPlan
            {
                RoomId = model.RoomId,
                WidthCm = model.WidthCm,
                LengthCm = model.LengthCm,
                ShapesJson = model.ShapesJson
            };

            await _roomPlanService.SavePlanAsync(plan, User.GetUserId());
            TempData["SuccessMessage"] = $"The plan of Room {room.RoomNumber} was saved.";
            return RedirectToAction("Details", "Rooms", new { id = model.RoomId });
        }

        // DELETE: Remove the drawing of a room
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var room = await _roomService.GetRoomByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            if (!await _roomPlanService.DeletePlanAsync(id))
            {
                TempData["ErrorMessage"] = "This room has occupied or reserved beds. Its plan cannot be removed.";
                return RedirectToAction("Details", "Rooms", new { id });
            }
            TempData["SuccessMessage"] = $"The plan of Room {room.RoomNumber} was removed.";
            return RedirectToAction("Details", "Rooms", new { id });
        }

        // The drawing must be a JSON list of shapes
        private static bool IsValidShapes(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 500000)
            {
                return false;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                return document.RootElement.ValueKind == JsonValueKind.Array
                    && document.RootElement.GetArrayLength() <= 1000;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
