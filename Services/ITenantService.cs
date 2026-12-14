using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public interface ITenantService
    {
        Task<List<Tenant>> GetTenantsAsync(
            string searchTerm,
            string? status,
            bool archived,
            int page,
            int pageSize);

        Task<int> GetTotalTenantsAsync(
            string searchTerm,
            string? status,
            bool archived);

        Task<List<Tenant>> GetAllTenantsAsync();
        Task<List<Tenant>> GetActiveTenantsAsync();
        Task<Tenant?> GetTenantByIdAsync(int id);

        // A tenant sees their own record. A parent/guardian sees their children's records.
        Task<List<Tenant>> GetTenantsForUserAsync(int userId, bool isGuardian);

        Task<List<BedAssignment>> GetStayHistoryAsync(int tenantId);

        // The bed of the tenant's most recent stay (also works after moving out)
        Task<int?> GetLastBedIdAsync(int tenantId);

        // A room for "Male" or "Female" only takes tenants of that sex ("Mixed" takes anyone).
        // Returns an error message, or null when the tenant may use the bed.
        Task<string?> CheckRoomRuleAsync(string sex, int bedId);

        // Every method below returns an error message, or null when it worked
        Task<string?> RegisterTenantAsync(Tenant tenant, bool isReservation);
        Task UpdateTenantAsync(Tenant tenant);
        Task<string?> CheckInAsync(int id, DateTime moveInDate);
        Task<string?> CancelReservationAsync(int id);
        Task<string?> TransferAsync(TransferViewModel model);
        Task<string?> MoveOutAsync(MoveOutViewModel model, int processedByUserId);
        Task<string?> SetArchivedAsync(int id, bool archived);
        Task DeleteTenantAsync(int id);
    }
}
