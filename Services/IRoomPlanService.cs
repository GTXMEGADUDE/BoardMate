using BoardMate.Models;

namespace BoardMate.Services
{
    public interface IRoomPlanService
    {
        Task<List<RoomPlan>> GetPlansAsync();
        Task<RoomPlan?> GetPlanByRoomIdAsync(int roomId);

        // Creates the plan of the room, or updates it if it already exists
        Task SavePlanAsync(RoomPlan plan, int updatedByUserId);

        // Every bed linked in the drawing must be a bed of this room, and linked only once.
        // Returns an error message, or null when the links are fine.
        Task<string?> CheckBedLinksAsync(int roomId, string shapesJson);

        // Removes a bed from every drawing (when the bed is deleted or moved to another room)
        Task UnlinkBedAsync(int bedId);
        Task<bool> DeletePlanAsync(int roomId);

        // Bed id -> label, status and occupant, as JSON for roomplan.js.
        // "myBedIds" are shown as "Your bed" in the tenant portal.
        Task<string> GetBedInfoJsonAsync(
            int roomId,
            bool showOccupants,
            List<int>? myBedIds = null);

        // List of the room's beds for the designer (to link bed shapes to bed records)
        Task<string> GetDesignerBedsJsonAsync(int roomId);
    }
}
