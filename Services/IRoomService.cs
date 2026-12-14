using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public interface IRoomService
    {
        Task<List<Room>> GetRoomsAsync();
        Task<Room?> GetRoomByIdAsync(int id);

        Task<bool> RoomNumberExistsAsync(
            string roomNumber,
            int? excludeId = null);

        Task CreateRoomAsync(Room room, bool createBeds);
        Task UpdateRoomAsync(Room room);

        // Returns an error when the room has tenants who do not match the new "For" (Male, Female or Mixed)
        Task<string?> CheckGenderChangeAsync(int roomId, string gender);

        // Returns an error message, or null when the room was deleted
        Task<string?> DeleteRoomAsync(int id);

        // Every room with its beds, tenants and plan (room map and dashboard)
        Task<List<RoomMapItem>> GetRoomMapAsync();
    }
}
