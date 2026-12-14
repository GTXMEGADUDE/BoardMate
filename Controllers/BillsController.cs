using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class BillsController : Controller
    {
        private readonly IBillingService _billingService;
        private readonly ITenantService _tenantService;
        private readonly IPaymentService _paymentService;
        private readonly IBedService _bedService;
        private readonly IRoomService _roomService;
        private readonly IMeterReadingService _meterReadingService;
        private readonly ISettingService _settingService;

        public BillsController(
            IBillingService billingService,
            ITenantService tenantService,
            IPaymentService paymentService,
            IBedService bedService,
            IRoomService roomService,
            IMeterReadingService meterReadingService,
            ISettingService settingService)
        {
            _billingService = billingService;
            _tenantService = tenantService;
            _paymentService = paymentService;
            _bedService = bedService;
            _roomService = roomService;
            _meterReadingService = meterReadingService;
            _settingService = settingService;
        }

        // READ: Display the bills with filters and pagination
        public async Task<IActionResult> Index(
            string searchTerm,
            int? year,
            int? month,
            string? status,
            int page = 1)
        {
            const int pageSize = 15;
            if (page < 1)
            {
                page = 1;
            }

            var bills = await _billingService.GetBillsAsync(year, month, status, searchTerm ?? string.Empty);
            var tenants = await _tenantService.GetAllTenantsAsync();

            var viewModel = new BillListViewModel
            {
                Bills = bills.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                SearchTerm = searchTerm ?? string.Empty,
                Year = year,
                Month = month,
                Status = status,
                TenantNames = tenants.ToDictionary(t => t.Id, t => t.FullName),
                TotalAmount = bills.Sum(b => b.TotalAmount),
                TotalUnpaid = bills.Where(b => !b.IsCarriedOver).Sum(b => Math.Max(0, b.Balance)),
                CurrentPage = page,
                PageSize = pageSize,
                TotalBills = bills.Count,
                TotalPages = (int)Math.Ceiling(bills.Count / (double)pageSize)
            };
            return View(viewModel);
        }

        // READ: Display one bill with the computation
        public async Task<IActionResult> Details(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            await LoadBillDetailsAsync(bill);
            return View(bill);
        }

        // GENERATE: Display the form
        [HttpGet]
        public async Task<IActionResult> Generate()
        {
            var lastMonth = DateTime.Today.AddMonths(-1);
            ViewBag.Year = lastMonth.Year;
            ViewBag.Month = lastMonth.Month;
            ViewBag.Rooms = await _roomService.GetRoomsAsync();
            ViewBag.Readings = await _meterReadingService.GetReadingsAsync(null, null);
            ViewBag.BilledPeriods = await _billingService.GetBilledPeriodsAsync();
            return View();
        }

        // GENERATE: Create the bills of the month for every tenant
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(int year, int month)
        {
            if (month < 1 || month > 12 || year < 2000 || year > 2100)
            {
                TempData["ErrorMessage"] = "Please choose a valid month.";
                return RedirectToAction(nameof(Generate));
            }

            if (new DateTime(year, month, 1) > DateTime.Today)
            {
                TempData["ErrorMessage"] = "You cannot bill a month that has not started yet.";
                return RedirectToAction(nameof(Generate));
            }

            var messages = new List<string>();
            int created = await _billingService.GenerateMonthlyBillsAsync(year, month, DateTime.Now, messages);
            string period = new DateTime(year, month, 1).ToString("MMMM yyyy");

            TempData["SuccessMessage"] = created == 0
                ? $"No new bills were created for {period}. Every tenant of that month already has a bill."
                : $"{created} bill(s) were created for {period}. Tenants and their parents/guardians were notified.";

            if (messages.Count > 0)
            {
                TempData["ErrorMessage"] = string.Join(" ", messages);
            }

            return RedirectToAction(nameof(Index), new { year, month });
        }

        // UPDATE: Display the edit form (other charges and late fee)
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            if (bill.IsCarriedOver)
            {
                TempData["ErrorMessage"] = "This bill was already carried over to a newer bill and can no longer be changed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new BillEditViewModel
            {
                Id = bill.Id,
                OtherCharges = bill.OtherCharges,
                OtherChargesDescription = bill.OtherChargesDescription,
                LateFee = bill.LateFee,
                DueDate = bill.DueDate
            };

            await FillBillInfoAsync(model, bill);
            return View(model);
        }

        // UPDATE: Save changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BillEditViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            if (bill.IsCarriedOver)
            {
                ModelState.AddModelError(string.Empty, "This bill was already carried over to a newer bill.");
            }

            decimal newTotal = bill.TotalAmount - bill.OtherCharges - bill.LateFee + model.OtherCharges + model.LateFee;
            if (newTotal < bill.AmountPaid)
            {
                ModelState.AddModelError("OtherCharges", "The new total would be lower than the amount already paid.");
            }

            if (!ModelState.IsValid)
            {
                await FillBillInfoAsync(model, bill);
                return View(model);
            }

            bill.OtherCharges = model.OtherCharges;
            bill.OtherChargesDescription = model.OtherChargesDescription;
            bill.LateFee = model.LateFee;
            bill.DueDate = model.DueDate.Date;
            await _billingService.UpdateBillAsync(bill);

            TempData["SuccessMessage"] = $"Bill {bill.BillNumber} was updated.";
            return RedirectToAction(nameof(Details), new { id = bill.Id });
        }

        // DELETE: Display confirmation
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            ViewBag.Tenant = await _tenantService.GetTenantByIdAsync(bill.TenantId);
            return View(bill);
        }

        // DELETE: Remove the bill
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            string billNumber = bill.BillNumber;
            string? error = await _billingService.DeleteBillAsync(id);

            if (error != null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["SuccessMessage"] = $"Bill {billNumber} was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // OVERDUE: List of accounts with past-due balances
        public async Task<IActionResult> Overdue()
        {
            var bills = (await _billingService.GetOpenBillsWithBalanceAsync())
                .Where(b => b.OverdueAmount > 0)
                .OrderByDescending(b => b.DaysOverdue)
                .ToList();

            ViewBag.Tenants = await _tenantService.GetAllTenantsAsync();
            ViewBag.BedNames = await _bedService.GetBedNamesAsync();
            return View(bills);
        }

        // OVERDUE: Send a reminder to the tenant and the parent/guardian
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendReminder(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            int sent = await _billingService.SendReminderAsync(id);
            var tenant = await _tenantService.GetTenantByIdAsync(bill.TenantId);

            if (sent == 0)
            {
                TempData["ErrorMessage"] = $"{tenant?.FullName} and the guardian have no BoardMate accounts. Please call {tenant?.ContactNumber} or {tenant?.GuardianContact}.";
            }
            else
            {
                TempData["SuccessMessage"] = $"Reminder sent to {sent} account(s) for {tenant?.FullName}.";
            }

            return RedirectToAction(nameof(Overdue));
        }

        // OVERDUE: Send reminders to everyone with a past-due balance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendAllReminders()
        {
            int accounts = 0, tenants = 0;
            var bills = await _billingService.GetOpenBillsWithBalanceAsync();

            foreach (var bill in bills.Where(b => b.OverdueAmount > 0))
            {
                int sent = await _billingService.SendReminderAsync(bill.Id);
                accounts += sent;
                if (sent > 0)
                {
                    tenants++;
                }
            }

            TempData["SuccessMessage"] = $"Reminders sent for {tenants} tenant(s) to {accounts} account(s). Tenants without accounts must be contacted by phone.";
            return RedirectToAction(nameof(Overdue));
        }

        private async Task LoadBillDetailsAsync(Bill bill)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(bill.TenantId);
            ViewBag.Tenant = tenant;
            ViewBag.Payments = await _paymentService.GetPaymentsByBillAsync(bill.Id);
            ViewBag.BedName = await _bedService.GetBedNameAsync(tenant?.BedId ?? await _tenantService.GetLastBedIdAsync(bill.TenantId));
            ViewBag.Setting = await _settingService.GetSettingAsync();
        }

        private async Task FillBillInfoAsync(BillEditViewModel model, Bill bill)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(bill.TenantId);
            model.BillNumber = bill.BillNumber;
            model.TenantName = tenant?.FullName ?? "";
            model.PeriodName = bill.PeriodName;
            model.RentAmount = bill.RentAmount;
            model.Utilities = bill.ElectricShare + bill.WaterShare;
            model.PreviousBalance = bill.PreviousBalance;
            model.AmountPaid = bill.AmountPaid;
        }
    }
}
