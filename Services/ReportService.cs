using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    // Dashboard numbers and the income, occupancy, collections and balances reports
    public class ReportService : IReportService
    {
        private readonly AppDbContext _context;
        private readonly IBillingService _billingService;
        private readonly IBedService _bedService;
        private readonly IRoomService _roomService;
        private readonly ISettingService _settingService;

        public ReportService(
            AppDbContext context,
            IBillingService billingService,
            IBedService bedService,
            IRoomService roomService,
            ISettingService settingService)
        {
            _context = context;
            _billingService = billingService;
            _bedService = bedService;
            _roomService = roomService;
            _settingService = settingService;
        }

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var beds = await _context.Beds.AsNoTracking().ToListAsync();
            var openBills = await _billingService.GetOpenBillsWithBalanceAsync();
            var setting = await _settingService.GetSettingAsync();

            // Payments made to bills (deposits are not income)
            var billPayments = await _context.Payments.AsNoTracking()
                .Where(p => p.BillId != null && p.PaymentDate >= thisMonth.AddMonths(-5))
                .ToListAsync();

            var model = new DashboardViewModel
            {
                BoardingHouseName = setting.BoardingHouseName,
                TotalRooms = await _context.Rooms.CountAsync(),
                TotalBeds = beds.Count,
                OccupiedBeds = beds.Count(b => b.Status == BedStatus.Occupied),
                ReservedBeds = beds.Count(b => b.Status == BedStatus.Reserved),
                VacantBeds = beds.Count(b => b.Status == BedStatus.Available),
                ActiveTenants = await _context.Tenants.CountAsync(t => t.Status == TenantStatus.Active),
                CollectionsThisMonth = billPayments.Where(p => p.PaymentDate >= thisMonth).Sum(p => p.Amount),
                OverdueAccounts = openBills.Count(b => b.OverdueAmount > 0),
                TotalOverdue = openBills.Sum(b => b.OverdueAmount),
                TotalDue = openBills.Sum(b => b.Balance),
                OverdueBills = openBills
                    .Where(b => b.OverdueAmount > 0)
                    .OrderByDescending(b => b.OverdueAmount)
                    .Take(5)
                    .ToList(),
                RecentPayments = await _context.Payments.AsNoTracking()
                    .OrderByDescending(p => p.PaymentDate)
                    .ThenByDescending(p => p.Id)
                    .Take(5)
                    .ToListAsync(),
                Rooms = await _roomService.GetRoomMapAsync(),
                Tenants = await _context.Tenants.AsNoTracking().ToDictionaryAsync(t => t.Id),
                BedNames = await _bedService.GetBedNamesAsync()
            };

            model.OccupancyRate = model.TotalBeds == 0
                ? 0
                : Math.Round(100m * model.OccupiedBeds / model.TotalBeds, 1);

            // Collections for the last 6 months
            for (int i = 5; i >= 0; i--)
            {
                var month = thisMonth.AddMonths(-i);
                model.MonthlyCollections.Add(new ChartItem
                {
                    Label = month.ToString("MMM"),
                    Value = billPayments
                        .Where(p => p.PaymentDate.Year == month.Year && p.PaymentDate.Month == month.Month)
                        .Sum(p => p.Amount)
                });
            }

            return model;
        }

        // Years that have bills or payments, plus this year
        public async Task<List<int>> GetReportYearsAsync()
        {
            var billYears = await _context.Bills.Select(b => b.Year).Distinct().ToListAsync();
            var paymentYears = await _context.Payments.Select(p => p.PaymentDate.Year).Distinct().ToListAsync();

            return billYears
                .Concat(paymentYears)
                .Append(DateTime.Today.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();
        }

        // INCOME: billed charges by billing month, collections by payment date
        public async Task<List<IncomeReportRow>> GetIncomeReportAsync(int year)
        {
            var bills = await _context.Bills.AsNoTracking()
                .Where(b => b.Year == year)
                .ToListAsync();
            var payments = await _context.Payments.AsNoTracking()
                .Where(p => p.PaymentDate.Year == year)
                .ToListAsync();

            var rows = new List<IncomeReportRow>();

            for (int month = 1; month <= 12; month++)
            {
                var monthBills = bills.Where(b => b.Month == month).ToList();
                var monthPayments = payments.Where(p => p.PaymentDate.Month == month).ToList();

                rows.Add(new IncomeReportRow
                {
                    Period = new DateTime(year, month, 1).ToString("MMMM"),
                    Rent = monthBills.Sum(b => b.RentAmount),
                    Utilities = monthBills.Sum(b => b.ElectricShare + b.WaterShare),
                    OtherCharges = monthBills.Sum(b => b.ApplianceFee + b.OtherCharges + b.LateFee),
                    TotalBilled = monthBills.Sum(b => b.CurrentCharges),
                    Collected = monthPayments.Where(p => p.BillId != null).Sum(p => p.Amount),
                    DepositsReceived = monthPayments.Where(p => p.PaymentFor == "Deposit").Sum(p => p.Amount)
                });
            }

            return rows;
        }

        // OCCUPANCY: beds of each room today
        public async Task<List<OccupancyReportRow>> GetOccupancyReportAsync()
        {
            var rooms = await _context.Rooms.AsNoTracking().OrderBy(r => r.RoomNumber).ToListAsync();
            var beds = await _context.Beds.AsNoTracking().ToListAsync();

            return rooms.Select(room =>
            {
                var roomBeds = beds.Where(b => b.RoomId == room.Id).ToList();
                int occupied = roomBeds.Count(b => b.Status == BedStatus.Occupied);

                return new OccupancyReportRow
                {
                    Room = "Room " + room.RoomNumber,
                    Capacity = room.Capacity,
                    Beds = roomBeds.Count,
                    Occupied = occupied,
                    Reserved = roomBeds.Count(b => b.Status == BedStatus.Reserved),
                    Available = roomBeds.Count(b => b.Status == BedStatus.Available),
                    OccupancyRate = roomBeds.Count == 0 ? 0 : Math.Round(100m * occupied / roomBeds.Count, 1)
                };
            }).ToList();
        }

        // OCCUPANCY: occupied bed-days / (beds x days) for each month of the year
        public async Task<List<MonthlyOccupancyRow>> GetMonthlyOccupancyAsync(int year)
        {
            int totalBeds = await _context.Beds.CountAsync();
            var stays = await _context.BedAssignments.AsNoTracking().ToListAsync();
            var rows = new List<MonthlyOccupancyRow>();

            for (int month = 1; month <= 12; month++)
            {
                var start = new DateTime(year, month, 1);
                if (start > DateTime.Today)
                {
                    break;
                }

                int days = DateTime.DaysInMonth(year, month);
                int occupiedDays = stays.Sum(a => BillingService.DaysInMonth(a.StartDate, a.EndDate, year, month));
                int availableDays = totalBeds * days;

                rows.Add(new MonthlyOccupancyRow
                {
                    Period = start.ToString("MMMM"),
                    OccupiedBedDays = occupiedDays,
                    AvailableBedDays = availableDays,
                    OccupancyRate = availableDays == 0 ? 0 : Math.Round(100m * occupiedDays / availableDays, 1)
                });
            }

            return rows;
        }

        // COLLECTIONS: every payment of the month, or of the whole year
        public async Task<List<Payment>> GetCollectionsAsync(int year, int? month)
        {
            var query = _context.Payments.AsNoTracking()
                .Where(p => p.PaymentDate.Year == year);

            if (month.HasValue)
            {
                query = query.Where(p => p.PaymentDate.Month == month.Value);
            }

            return await query
                .OrderBy(p => p.PaymentDate)
                .ThenBy(p => p.Id)
                .ToListAsync();
        }

        // BALANCES: who still owes money, and how much is past due
        public async Task<List<BalanceReportRow>> GetBalancesReportAsync()
        {
            var bills = await _billingService.GetOpenBillsWithBalanceAsync();
            var tenants = await _context.Tenants.AsNoTracking().ToDictionaryAsync(t => t.Id);
            var bedNames = await _bedService.GetBedNamesAsync();
            var rows = new List<BalanceReportRow>();

            foreach (var bill in bills)
            {
                if (!tenants.TryGetValue(bill.TenantId, out var tenant))
                {
                    continue;
                }

                rows.Add(new BalanceReportRow
                {
                    TenantId = tenant.Id,
                    TenantName = tenant.FullName,
                    Bed = tenant.BedId == null ? "(moved out)" : bedNames.GetValueOrDefault(tenant.BedId.Value, "-"),
                    Status = tenant.Status,
                    GuardianName = tenant.GuardianName ?? "",
                    GuardianContact = tenant.GuardianContact ?? "",
                    LatestBill = $"{bill.BillNumber} ({bill.PeriodName})",
                    DueDate = bill.DueDate,
                    Balance = bill.Balance,
                    Overdue = bill.OverdueAmount,
                    DaysOverdue = bill.DaysOverdue
                });
            }

            return rows
                .OrderByDescending(r => r.Overdue)
                .ThenByDescending(r => r.Balance)
                .ToList();
        }
    }
}
