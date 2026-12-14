using BoardMate.Models;

namespace BoardMate.Services
{
    public interface IUserService
    {
        Task<List<User>> GetUsersAsync(string? role);

        Task<User?> GetUserByIdAsync(int id);

        Task<User?> GetUserByUsernameAsync(string username);

        // User id -> full name (to show who received, recorded or posted something)
        Task<Dictionary<int, string>> GetUserNamesAsync();

        Task<bool> UsernameExistsAsync(
            string username,
            int? excludeId = null);

        Task CreateUserAsync(User user, string password);
        Task UpdateUserAsync(User user);
        Task SetPasswordAsync(int id, string password);
        // Returns an error message, or null when the account was deleted
        Task<string?> DeleteUserAsync(int id);

        bool VerifyPassword(User user, string password);
    }
}
