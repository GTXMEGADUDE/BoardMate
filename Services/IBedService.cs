using BoardMate.Models;

namespace BoardMate.Services
{
    public interface IBedService
    {
        Task<List<Bed>> GetBedsAsync(int? roomId, string? status);
        Task<Bed?> GetBedByIdAsync(int id);
        Task<List<Bed>> GetBedsByRoomAsync(int roomId);
        Task<List<Bed>> GetAvailableBedsAsync();
        Task<int> CountBedsInRoomAsync(int roomId);

        Task<bool> BedLabelExistsAsync(
            int roomId,
            string bedLabel,
            int? excludeId = null);

        Task<HashSet<int>> GetDeletableBedIdsAsync(int? roomId = null);
        Task<bool> CanDeleteBedAsync(int id);
        Task<List<BedAssignment>> GetBedHistoryAsync(int bedId);

        Task CreateBedAsync(Bed bed);
        Task UpdateBedAsync(Bed bed);

        // Returns an error message, or null when the bed was deleted
        Task<string?> DeleteBedAsync(int id);

        // "Room 101 - Bed A"
        Task<string> GetBedNameAsync(int? bedId);
        Task<Dictionary<int, string>> GetBedNamesAsync();
    }
}
