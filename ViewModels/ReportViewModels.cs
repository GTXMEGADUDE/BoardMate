namespace BoardMate.ViewModels
{
    public class IncomeReportRow
    {
        public string Period { get; set; } = string.Empty;
        public decimal Rent { get; set; }
        public decimal Utilities { get; set; }
        public decimal OtherCharges { get; set; }
        public decimal TotalBilled { get; set; }
        public decimal Collected { get; set; }
        public decimal DepositsReceived { get; set; }
    }

    public class OccupancyReportRow
    {
        public string Room { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public int Beds { get; set; }
        public int Occupied { get; set; }
        public int Reserved { get; set; }
        public int Available { get; set; }
        public decimal OccupancyRate { get; set; }
    }

    public class MonthlyOccupancyRow
    {
        public string Period { get; set; } = string.Empty;
        public int OccupiedBedDays { get; set; }
        public int AvailableBedDays { get; set; }
        public decimal OccupancyRate { get; set; }
    }

    public class BalanceReportRow
    {
        public int TenantId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string Bed { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string GuardianName { get; set; } = string.Empty;
        public string GuardianContact { get; set; } = string.Empty;
        public string LatestBill { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public decimal Balance { get; set; }
        public decimal Overdue { get; set; }
        public int DaysOverdue { get; set; }
    }
}
