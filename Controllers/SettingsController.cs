using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    // Boarding house details, default utility rates, due day and late fee
    [Authorize(Roles = Roles.Owner)]
    public class SettingsController : Controller
    {
        private readonly ISettingService _settingService;

        public SettingsController(ISettingService settingService)
        {
            _settingService = settingService;
        }

        // UPDATE: Display the edit form
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var setting = await _settingService.GetSettingAsync();

            var model = new SettingFormViewModel
            {
                BoardingHouseName = setting.BoardingHouseName,
                Address = setting.Address,
                OwnerName = setting.OwnerName,
                ContactNumber = setting.ContactNumber,
                ElectricRate = setting.ElectricRate,
                WaterRate = setting.WaterRate,
                DueDay = setting.DueDay,
                LateFee = setting.LateFee,
                Curfew = setting.Curfew,
                HouseRules = setting.HouseRules
            };
            return View(model);
        }

        // UPDATE: Save changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SettingFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var setting = await _settingService.GetSettingAsync();
            setting.BoardingHouseName = model.BoardingHouseName;
            setting.Address = model.Address;
            setting.OwnerName = model.OwnerName;
            setting.ContactNumber = model.ContactNumber;
            setting.ElectricRate = model.ElectricRate;
            setting.WaterRate = model.WaterRate;
            setting.DueDay = model.DueDay;
            setting.LateFee = model.LateFee;
            setting.Curfew = model.Curfew;
            setting.HouseRules = model.HouseRules;
            await _settingService.UpdateSettingAsync(setting);

            TempData["SuccessMessage"] = "The settings were saved.";
            return RedirectToAction(nameof(Edit));
        }
    }
}
