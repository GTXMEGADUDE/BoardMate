using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<User> _hasher = new PasswordHasher<User>();

        public UserService(AppDbContext context)
        {
            _context = context;
        }

        // READ: All accounts, optionally of one role
        public async Task<List<User>> GetUsersAsync(string? role)
        {
            var query = _context.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(role))
            {
                query = query.Where(u => u.Role == role);
            }

            return await query
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync();
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<User?> GetUserByUsernameAsync(string username)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username.Trim());
        }

        public async Task<Dictionary<int, string>> GetUserNamesAsync()
        {
            return await _context.Users.AsNoTracking()
                .ToDictionaryAsync(u => u.Id, u => u.FullName);
        }

        // Check if the username is already used by another account
        public async Task<bool> UsernameExistsAsync(
            string username,
            int? excludeId = null)
        {
            return await _context.Users.AnyAsync(u =>
                u.Username == username.Trim() &&
                (!excludeId.HasValue || u.Id != excludeId.Value));
        }

        // CREATE
        public async Task CreateUserAsync(User user, string password)
        {
            user.Username = user.Username.Trim();
            user.PasswordHash = _hasher.HashPassword(user, password);
            user.CreatedAt = DateTime.UtcNow;
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }

        // UPDATE
        public async Task UpdateUserAsync(User user)
        {
            user.UpdatedAt = DateTime.UtcNow;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task SetPasswordAsync(int id, string password)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                user.PasswordHash = _hasher.HashPassword(user, password);
                user.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        // DELETE: tenant records are unlinked and the user's notifications are removed by the database.
        // An account named on receipts, readings, notices or room plans is kept so those records stay correct.
        public async Task<string?> DeleteUserAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return "Account not found.";
            }

            var used = new List<string>();
            int receipts = await _context.Payments.CountAsync(p => p.ReceivedByUserId == id);
            int readings = await _context.MeterReadings.CountAsync(r => r.RecordedByUserId == id);
            int notices = await _context.Notices.CountAsync(n => n.PostedByUserId == id);
            int plans = await _context.RoomPlans.CountAsync(p => p.UpdatedByUserId == id);
            if (receipts > 0) used.Add($"{receipts} receipt(s)");
            if (readings > 0) used.Add($"{readings} meter reading(s)");
            if (notices > 0) used.Add($"{notices} notice(s)");
            if (plans > 0) used.Add($"{plans} room plan(s)");

            if (used.Count > 0)
            {
                return $"This account is named on {string.Join(", ", used)}, so it cannot be deleted. Edit it and untick Active to stop it from logging in.";
            }

            var linked = await _context.Tenants
                .Where(t => t.UserId == id || t.GuardianUserId == id)
                .ToListAsync();

            foreach (var tenant in linked)
            {
                if (tenant.UserId == id) tenant.UserId = null;
                if (tenant.GuardianUserId == id) tenant.GuardianUserId = null;
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return null;
        }

        public bool VerifyPassword(User user, string password)
        {
            return _hasher.VerifyHashedPassword(user, user.PasswordHash, password)
                != PasswordVerificationResult.Failed;
        }
    }
}
