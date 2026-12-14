using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;

namespace BoardMate.Controllers
{
    // Income, occupancy, collections and balances. Each report can be printed (Save as PDF)
    // or exported to a CSV file that opens in Excel.
    [Authorize(Roles = Roles.Owner)]
    public class ReportsController : Controller
    {
        private readonly IReportService _reportService;
        private readonly ITenantService _tenantService;

        public ReportsController(IReportService reportService, ITenantService tenantService)
        {
            _reportService = reportService;
            _tenantService = tenantService;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Years = await _reportService.GetReportYearsAsync();
            return View();
        }

        // INCOME: billed and collected per month of the year
        public async Task<IActionResult> Income(int? year, string? export)
        {
            int selectedYear = year ?? DateTime.Today.Year;
            var rows = await _reportService.GetIncomeReportAsync(selectedYear);

            if (export == "csv")
            {
                var lines = new List<string[]> { new[] { "Month", "Rent", "Utilities", "Other Charges", "Total Billed", "Collected", "Deposits Received" } };
                lines.AddRange(rows.Select(r => new[] { r.Period, Money(r.Rent), Money(r.Utilities), Money(r.OtherCharges), Money(r.TotalBilled), Money(r.Collected), Money(r.DepositsReceived) }));
                lines.Add(new[] { "TOTAL", Money(rows.Sum(r => r.Rent)), Money(rows.Sum(r => r.Utilities)), Money(rows.Sum(r => r.OtherCharges)), Money(rows.Sum(r => r.TotalBilled)), Money(rows.Sum(r => r.Collected)), Money(rows.Sum(r => r.DepositsReceived)) });
                return Csv($"income-report-{selectedYear}.csv", lines);
            }

            ViewBag.Year = selectedYear;
            ViewBag.Years = await _reportService.GetReportYearsAsync();
            return View(rows);
        }

        // OCCUPANCY: beds per room today, and the occupancy rate of each month
        public async Task<IActionResult> Occupancy(int? year, string? export)
        {
            int selectedYear = year ?? DateTime.Today.Year;
            var rows = await _reportService.GetOccupancyReportAsync();
            var monthly = await _reportService.GetMonthlyOccupancyAsync(selectedYear);

            if (export == "csv")
            {
                var lines = new List<string[]> { new[] { "Room", "Capacity", "Beds", "Occupied", "Reserved", "Available", "Occupancy Rate (%)" } };
                lines.AddRange(rows.Select(r => new[] { r.Room, r.Capacity.ToString(), r.Beds.ToString(), r.Occupied.ToString(), r.Reserved.ToString(), r.Available.ToString(), r.OccupancyRate.ToString("0.0") }));
                lines.Add(new string[0]);
                lines.Add(new[] { "Month", "Occupied Bed-Days", "Available Bed-Days", "Occupancy Rate (%)" });
                lines.AddRange(monthly.Select(m => new[] { m.Period, m.OccupiedBedDays.ToString(), m.AvailableBedDays.ToString(), m.OccupancyRate.ToString("0.0") }));
                return Csv($"occupancy-report-{selectedYear}.csv", lines);
            }

            ViewBag.Year = selectedYear;
            ViewBag.Years = await _reportService.GetReportYearsAsync();
            ViewBag.Monthly = monthly;
            return View(rows);
        }

        // COLLECTIONS: every payment of the month or of the whole year
        public async Task<IActionResult> Collections(int? year, int? month, string? export)
        {
            int selectedYear = year ?? DateTime.Today.Year;
            var payments = await _reportService.GetCollectionsAsync(selectedYear, month);
            var tenants = await _tenantService.GetAllTenantsAsync();
            string period = month == null ? selectedYear.ToString() : new DateTime(selectedYear, month.Value, 1).ToString("MMMM yyyy");

            if (export == "csv")
            {
                var lines = new List<string[]> { new[] { "Date", "Receipt No.", "Tenant", "Payment For", "Method", "Reference No.", "Amount" } };
                lines.AddRange(payments.Select(p => new[]
                {
                    p.PaymentDate.ToString("yyyy-MM-dd"), p.ReceiptNumber, tenants.FirstOrDefault(t => t.Id == p.TenantId)?.FullName ?? "-",
                    p.PaymentFor, p.Method, p.ReferenceNumber ?? "", Money(p.Amount)
                }));
                lines.Add(new[] { "", "", "", "", "", "TOTAL", Money(payments.Sum(p => p.Amount)) });
                return Csv($"collections-{period.Replace(' ', '-').ToLower()}.csv", lines);
            }

            ViewBag.Year = selectedYear;
            ViewBag.Month = month;
            ViewBag.Period = period;
            ViewBag.Years = await _reportService.GetReportYearsAsync();
            ViewBag.Tenants = tenants;
            return View(payments);
        }

        // BALANCES: who still owes money, and how much is past due
        public async Task<IActionResult> Balances(string? export)
        {
            var rows = await _reportService.GetBalancesReportAsync();

            if (export == "csv")
            {
                var lines = new List<string[]> { new[] { "Tenant", "Bed", "Status", "Guardian", "Guardian Contact", "Latest Bill", "Due Date", "Balance", "Overdue", "Days Overdue" } };
                lines.AddRange(rows.Select(r => new[] { r.TenantName, r.Bed, r.Status, r.GuardianName, r.GuardianContact, r.LatestBill, r.DueDate.ToString("yyyy-MM-dd"), Money(r.Balance), Money(r.Overdue), r.DaysOverdue.ToString() }));
                lines.Add(new[] { "TOTAL", "", "", "", "", "", "", Money(rows.Sum(r => r.Balance)), Money(rows.Sum(r => r.Overdue)), "" });
                return Csv($"balances-due-{DateTime.Today:yyyy-MM-dd}.csv", lines);
            }

            return View(rows);
        }

        private static string Money(decimal value) => value.ToString("0.00");

        // Builds a CSV file. The UTF-8 marker at the start makes Excel show the peso sign and Ñ correctly.
        private FileContentResult Csv(string fileName, List<string[]> lines)
        {
            var builder = new StringBuilder();

            foreach (var line in lines)
            {
                builder.AppendLine(string.Join(",", line.Select(value => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"")));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
            return File(bytes, "text/csv", fileName);
        }
    }
}
