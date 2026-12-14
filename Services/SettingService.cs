using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class SettingService : ISettingService
    {
        private readonly AppDbContext _context;

        public SettingService(AppDbContext context)
        {
            _context = context;
        }

        // There is only one settings row. It is created if it does not exist yet.
        public async Task<Setting> GetSettingAsync()
        {
            var setting = await _context.Settings.OrderBy(s => s.Id).FirstOrDefaultAsync();

            if (setting == null)
            {
                setting = new Setting
                {
                    BoardingHouseName = "My Boarding House",
                    ElectricRate = 12.50m,
                    WaterRate = 35m,
                    DueDay = 5,
                    LateFee = 100,
                    Curfew = "10:00 PM"
                };
                _context.Settings.Add(setting);
                await _context.SaveChangesAsync();
            }

            return setting;
        }

        // UPDATE
        public async Task UpdateSettingAsync(Setting setting)
        {
            setting.UpdatedAt = DateTime.UtcNow;
            _context.Settings.Update(setting);
            await _context.SaveChangesAsync();
        }
    }
}
