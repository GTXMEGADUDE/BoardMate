using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class BedService : IBedService
    {
        private readonly AppDbContext _context;
        private readonly IRoomPlanService _roomPlanService;

        public BedService(AppDbContext context, IRoomPlanService roomPlanService)
        {
            _context = context;
            _roomPlanService = roomPlanService;
        }

        // READ: Beds, optionally of one room or one status
        public async Task<List<Bed>> GetBedsAsync(int? roomId, string? status)
        {
            var query = _context.Beds.AsNoTracking();

            if (roomId.HasValue)
            {
                query = query.Where(b => b.RoomId == roomId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(b => b.Status == status);
            }

            var beds = await query.ToListAsync();
            var roomNumbers = await _context.Rooms.AsNoTracking()
                .ToDictionaryAsync(r => r.Id, r => r.RoomNumber);

            return beds
                .OrderBy(b => roomNumbers.GetValueOrDefault(b.RoomId))
                .ThenBy(b => b.BedLabel)
                .ToList();
        }

        public async Task<Bed?> GetBedByIdAsync(int id)
        {
            return await _context.Beds
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<List<Bed>> GetBedsByRoomAsync(int roomId)
        {
            return await _context.Beds.AsNoTracking()
                .Where(b => b.RoomId == roomId)
                .OrderBy(b => b.BedLabel)
                .ToListAsync();
        }

        public async Task<List<Bed>> GetAvailableBedsAsync()
        {
            return await _context.Beds.AsNoTracking()
                .Where(b => b.Status == BedStatus.Available)
                .ToListAsync();
        }

        public async Task<int> CountBedsInRoomAsync(int roomId)
        {
            return await _context.Beds.CountAsync(b => b.RoomId == roomId);
        }

        public async Task<bool> BedLabelExistsAsync(
            int roomId,
            string bedLabel,
            int? excludeId = null)
        {
            return await _context.Beds.AnyAsync(b =>
                b.RoomId == roomId &&
                b.BedLabel == bedLabel.Trim() &&
                (!excludeId.HasValue || b.Id != excludeId.Value));
        }

        // A stale Available status must never override a tenant link or billing history.
        private IQueryable<Bed> DeletableBeds() =>
            _context.Beds.Where(b => b.Status == BedStatus.Available
                && !_context.Tenants.Any(t => t.BedId == b.Id)
                && !_context.BedAssignments.Any(a => a.BedId == b.Id));

        public async Task<HashSet<int>> GetDeletableBedIdsAsync(int? roomId = null) =>
            await DeletableBeds().Where(b => roomId == null || b.RoomId == roomId)
                .Select(b => b.Id).ToHashSetAsync();

        public Task<bool> CanDeleteBedAsync(int id) =>
            DeletableBeds().AnyAsync(b => b.Id == id);

        public async Task<List<BedAssignment>> GetBedHistoryAsync(int bedId)
        {
            return await _context.BedAssignments.AsNoTracking()
                .Where(a => a.BedId == bedId)
                .OrderByDescending(a => a.StartDate)
                .ToListAsync();
        }

        // CREATE
        public async Task CreateBedAsync(Bed bed)
        {
            bed.BedLabel = bed.BedLabel.Trim();
            bed.Status = BedStatus.Available;
            bed.CreatedAt = DateTime.UtcNow;
            _context.Beds.Add(bed);
            await _context.SaveChangesAsync();
        }

        // UPDATE
        public async Task UpdateBedAsync(Bed bed)
        {
            // A bed moved to another room is removed from the old room's drawing
            bool movedRoom = _context.Entry(bed).State != EntityState.Detached &&
                _context.Entry(bed).Property(b => b.RoomId).IsModified;

            bed.UpdatedAt = DateTime.UtcNow;
            _context.Beds.Update(bed);
            await _context.SaveChangesAsync();

            if (movedRoom)
            {
                await _roomPlanService.UnlinkBedAsync(bed.Id);
            }
        }

        // DELETE: only available beds without tenant history
        public async Task<string?> DeleteBedAsync(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);
            var bed = await DeletableBeds().SingleOrDefaultAsync(b => b.Id == id);
            if (bed == null)
            {
                return "Cannot delete this bed. Only available beds with no tenant links or assignment history can be deleted.";
            }

            _context.Beds.Remove(bed);
            await _context.SaveChangesAsync();
            await _roomPlanService.UnlinkBedAsync(id);
            await transaction.CommitAsync();
            return null;
        }

        public async Task<string> GetBedNameAsync(int? bedId)
        {
            if (bedId == null)
            {
                return "-";
            }

            var names = await GetBedNamesAsync();
            return names.GetValueOrDefault(bedId.Value, "-");
        }

        // Bed id -> "Room 101 - Bed A"
        public async Task<Dictionary<int, string>> GetBedNamesAsync()
        {
            var rooms = await _context.Rooms.AsNoTracking()
                .ToDictionaryAsync(r => r.Id, r => r.RoomNumber);
            var beds = await _context.Beds.AsNoTracking().ToListAsync();

            return beds.ToDictionary(
                b => b.Id,
                b => $"Room {rooms.GetValueOrDefault(b.RoomId)} - {b.BedLabel}");
        }
    }
}
