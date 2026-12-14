using BoardMate.Models;

namespace BoardMate.Services
{
    public interface IMeterReadingService
    {
        Task<List<MeterReading>> GetReadingsAsync(int? year, int? month);
        Task<MeterReading?> GetReadingByIdAsync(int id);
        Task<List<MeterReading>> GetReadingsByRoomAsync(int roomId, int take);

        // The most recent reading before the given month (fills in the "previous" values)
        Task<MeterReading?> GetLatestBeforeAsync(int roomId, int year, int month);

        Task<bool> ReadingExistsAsync(
            int roomId,
            int year,
            int month,
            int? excludeId = null);

        Task CreateReadingAsync(MeterReading reading);
        Task UpdateReadingAsync(MeterReading reading);
        Task DeleteReadingAsync(int id);
    }
}
