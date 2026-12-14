using BoardMate.Models;

namespace BoardMate.ViewModels
{
    public class ChartItem
    {
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    public class DashboardViewModel
    {
        public string BoardingHouseName { get; set; } = string.Empty;
        public int TotalRooms { get; set; }
        public int TotalBeds { get; set; }
        public int OccupiedBeds { get; set; }
        public int ReservedBeds { get; set; }
        public int VacantBeds { get; set; }
        public int ActiveTenants { get; set; }
        public decimal CollectionsThisMonth { get; set; }
        public int OverdueAccounts { get; set; }
        public decimal TotalOverdue { get; set; }
        public decimal TotalDue { get; set; }
        public decimal OccupancyRate { get; set; }
        public List<ChartItem> MonthlyCollections { get; set; } = new();
        public List<Bill> OverdueBills { get; set; } = new();
        public List<Payment> RecentPayments { get; set; } = new();
        public List<RoomMapItem> Rooms { get; set; } = new();

        // Tenant id -> tenant, bed id -> "Room 101 - Bed A"
        public Dictionary<int, Tenant> Tenants { get; set; } = new();
        public Dictionary<int, string> BedNames { get; set; } = new();
    }

    // A room with its beds, tenants and plan (room map, room details, dashboard)
    public class RoomMapItem
    {
        public Room Room { get; set; } = new();
        public List<BedMapItem> Beds { get; set; } = new();
        public RoomPlan? Plan { get; set; }

        // Bed statuses for roomplan.js, as JSON
        public string BedInfoJson { get; set; } = "{}";
    }

    public class BedMapItem
    {
        public Bed Bed { get; set; } = new();
        public Tenant? Tenant { get; set; }
    }

    // Sent to roomplan.js so the drawing can color each bed by its status
    public class PlanBedInfo
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Occupant { get; set; } = string.Empty;
        public bool IsMine { get; set; }
    }
}
