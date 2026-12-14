using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public class RoomService : IRoomService
    {
        private readonly AppDbContext _context;
        private readonly IRoomPlanService _roomPlanService;

        public RoomService(AppDbContext context, IRoomPlanService roomPlanService)
        {
            _context = context;
            _roomPlanService = roomPlanService;
        }

        // READ: All rooms by room number
        public async Task<List<Room>> GetRoomsAsync()
        {
            return await _context.Rooms.AsNoTracking()
                .OrderBy(r => r.RoomNumber)
                .ToListAsync();
        }

        public async Task<Room?> GetRoomByIdAsync(int id)
        {
            return await _context.Rooms
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        // Check if the room number is already used by another room
        public async Task<bool> RoomNumberExistsAsync(
            string roomNumber,
            int? excludeId = null)
        {
            return await _context.Rooms.AnyAsync(r =>
                r.RoomNumber == roomNumber.Trim() &&
                (!excludeId.HasValue || r.Id != excludeId.Value));
        }

        // CREATE: optionally with one bed per person of capacity (Bed A, Bed B...)
        public async Task CreateRoomAsync(Room room, bool createBeds)
        {
            room.RoomNumber = room.RoomNumber.Trim();
            room.CreatedAt = DateTime.UtcNow;
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            if (createBeds)
            {
                for (int i = 0; i < room.Capacity; i++)
                {
                    _context.Beds.Add(new Bed
                    {
                        RoomId = room.Id,
                        BedLabel = "Bed " + (char)('A' + i),
                        BedType = "Single",
                        MonthlyRate = room.MonthlyRate,
                        Status = BedStatus.Available,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _context.SaveChangesAsync();
            }
        }

        // UPDATE
        public async Task UpdateRoomAsync(Room room)
        {
            room.UpdatedAt = DateTime.UtcNow;
            _context.Rooms.Update(room);
            await _context.SaveChangesAsync();
        }

        public async Task<string?> CheckGenderChangeAsync(int roomId, string gender)
        {
            if (gender == "Mixed")
            {
                return null;
            }

            var bedIds = await _context.Beds
                .Where(b => b.RoomId == roomId)
                .Select(b => b.Id)
                .ToListAsync();

            int others = await _context.Tenants.CountAsync(t =>
                t.BedId != null && bedIds.Contains(t.BedId.Value) && t.Sex != gender &&
                (t.Status == TenantStatus.Active || t.Status == TenantStatus.Reserved));

            return others == 0
                ? null
                : $"This room has {others} tenant(s) who are not {gender.ToLower()}. Move them first or keep the room as Mixed.";
        }

        // DELETE: only rooms without beds. The room plan is removed by the database.
        public async Task<string?> DeleteRoomAsync(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                return "Room not found.";
            }

            if (await _context.Beds.AnyAsync(b => b.RoomId == id))
            {
                return $"Room {room.RoomNumber} still has beds. Delete its beds first.";
            }

            if (await _context.MeterReadings.AnyAsync(r => r.RoomId == id))
            {
                return $"Room {room.RoomNumber} has meter readings used by old bills, so it cannot be deleted.";
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<List<RoomMapItem>> GetRoomMapAsync()
        {
            var rooms = await GetRoomsAsync();
            var beds = await _context.Beds.AsNoTracking()
                .OrderBy(b => b.BedLabel)
                .ToListAsync();
            var plans = await _context.RoomPlans.AsNoTracking().ToListAsync();

            // Tenants who are living in or have reserved a bed
            var tenants = await _context.Tenants.AsNoTracking()
                .Where(t => t.BedId != null &&
                    (t.Status == TenantStatus.Active || t.Status == TenantStatus.Reserved))
                .ToListAsync();

            var items = new List<RoomMapItem>();

            foreach (var room in rooms)
            {
                var item = new RoomMapItem
                {
                    Room = room,
                    Plan = plans.FirstOrDefault(p => p.RoomId == room.Id),
                    BedInfoJson = await _roomPlanService.GetBedInfoJsonAsync(room.Id, true)
                };

                foreach (var bed in beds.Where(b => b.RoomId == room.Id))
                {
                    item.Beds.Add(new BedMapItem
                    {
                        Bed = bed,
                        Tenant = tenants.FirstOrDefault(t => t.BedId == bed.Id)
                    });
                }

                items.Add(item);
            }

            return items;
        }
    }
}
