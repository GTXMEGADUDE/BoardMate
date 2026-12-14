using BoardMate.Models;

namespace BoardMate.ViewModels
{
    // What a tenant or parent/guardian sees about one tenant in the portal
    public class PortalTenantViewModel
    {
        public Tenant Tenant { get; set; } = new();
        public string BedName { get; set; } = string.Empty;
        public Room? Room { get; set; }
        public RoomPlan? Plan { get; set; }
        public string BedInfoJson { get; set; } = "{}";
        public Bill? LatestBill { get; set; }
        public decimal Balance { get; set; }
        public decimal OverdueAmount { get; set; }
        public List<Bill> RecentBills { get; set; } = new();
        public List<Payment> RecentPayments { get; set; } = new();
        public List<string> RoommateNames { get; set; } = new();
    }
}
