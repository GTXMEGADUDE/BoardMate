using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class MeterReadingService : IMeterReadingService
    {
        private readonly AppDbContext _context;

        public MeterReadingService(AppDbContext context)
        {
            _context = context;
        }

        // READ: Newest month first
        public async Task<List<MeterReading>> GetReadingsAsync(int? year, int? month)
        {
            var query = _context.MeterReadings.AsNoTracking();

            if (year.HasValue)
            {
                query = query.Where(r => r.Year == year.Value);
            }

            if (month.HasValue)
            {
                query = query.Where(r => r.Month == month.Value);
            }

            return await query
                .OrderByDescending(r => r.Year)
                .ThenByDescending(r => r.Month)
                .ThenBy(r => r.RoomId)
                .ToListAsync();
        }

        public async Task<MeterReading?> GetReadingByIdAsync(int id)
        {
            return await _context.MeterReadings
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<List<MeterReading>> GetReadingsByRoomAsync(int roomId, int take)
        {
            return await _context.MeterReadings.AsNoTracking()
                .Where(r => r.RoomId == roomId)
                .OrderByDescending(r => r.Year)
                .ThenByDescending(r => r.Month)
                .Take(take)
                .ToListAsync();
        }

        public async Task<MeterReading?> GetLatestBeforeAsync(int roomId, int year, int month)
        {
            int period = year * 100 + month;

            return await _context.MeterReadings.AsNoTracking()
                .Where(r => r.RoomId == roomId && (r.Year * 100 + r.Month) < period)
                .OrderByDescending(r => r.Year)
                .ThenByDescending(r => r.Month)
                .FirstOrDefaultAsync();
        }

        // Check if the room already has a reading for the month
        public async Task<bool> ReadingExistsAsync(
            int roomId,
            int year,
            int month,
            int? excludeId = null)
        {
            return await _context.MeterReadings.AnyAsync(r =>
                r.RoomId == roomId &&
                r.Year == year &&
                r.Month == month &&
                (!excludeId.HasValue || r.Id != excludeId.Value));
        }

        // CREATE
        public async Task CreateReadingAsync(MeterReading reading)
        {
            reading.CreatedAt = DateTime.UtcNow;
            _context.MeterReadings.Add(reading);
            await _context.SaveChangesAsync();
        }

        // UPDATE
        public async Task UpdateReadingAsync(MeterReading reading)
        {
            reading.UpdatedAt = DateTime.UtcNow;
            _context.MeterReadings.Update(reading);
            await _context.SaveChangesAsync();
        }

        // DELETE
        public async Task DeleteReadingAsync(int id)
        {
            var reading = await _context.MeterReadings.FindAsync(id);
            if (reading != null)
            {
                _context.MeterReadings.Remove(reading);
                await _context.SaveChangesAsync();
            }
        }
    }
}
