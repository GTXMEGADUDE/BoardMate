using BoardMate.Models;

namespace BoardMate.Services
{
    public interface ISettingService
    {
        Task<Setting> GetSettingAsync();
        Task UpdateSettingAsync(Setting setting);
    }
}
