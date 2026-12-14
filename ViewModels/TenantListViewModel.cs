using BoardMate.Models;

namespace BoardMate.ViewModels
{
    public class TenantListViewModel
    {
        public List<Tenant> Tenants { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
        public string? Status { get; set; }
        public bool Archived { get; set; }

        // Tenant id -> unpaid balance, bed id -> "Room 101 - Bed A"
        public Dictionary<int, decimal> Balances { get; set; } = new();
        public Dictionary<int, string> BedNames { get; set; } = new();

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalTenants { get; set; }
    }
}
