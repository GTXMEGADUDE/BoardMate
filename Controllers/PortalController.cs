using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    // Pages for tenants and parents/guardians. They can only see their own records.
    [Authorize(Roles = Roles.Portal)]
    public class PortalController : Controller
    {
        private readonly ITenantService _tenantService;
        private readonly IBedService _bedService;
        private readonly IRoomService _roomService;
        private readonly IRoomPlanService _roomPlanService;
        private readonly IBillingService _billingService;
        private readonly IPaymentService _paymentService;
        private readonly INoticeService _noticeService;
        private readonly INotificationService _notificationService;
        private readonly ISettingService _settingService;
        private readonly IUserService _userService;

        public PortalController(
            ITenantService tenantService,
            IBedService bedService,
            IRoomService roomService,
            IRoomPlanService roomPlanService,
            IBillingService billingService,
            IPaymentService paymentService,
            INoticeService noticeService,
            INotificationService notificationService,
            ISettingService settingService,
            IUserService userService)
        {
            _tenantService = tenantService;
            _bedService = bedService;
            _roomService = roomService;
            _roomPlanService = roomPlanService;
            _billingService = billingService;
            _paymentService = paymentService;
            _noticeService = noticeService;
            _notificationService = notificationService;
            _settingService = settingService;
            _userService = userService;
        }

        // MY ACCOUNT: bed, room plan, current bill and balance
        public async Task<IActionResult> Index()
        {
            var models = new List<PortalTenantViewModel>();
            var allTenants = await _tenantService.GetAllTenantsAsync();

            foreach (var tenant in await MyTenantsAsync())
            {
                var latestBill = await _billingService.GetLatestOpenBillAsync(tenant.Id);
                var model = new PortalTenantViewModel
                {
                    Tenant = tenant,
                    BedName = await _bedService.GetBedNameAsync(tenant.BedId),
                    LatestBill = latestBill,
                    Balance = await _billingService.GetOutstandingBalanceAsync(tenant.Id),
                    OverdueAmount = latestBill?.OverdueAmount ?? 0,
                    RecentBills = (await _billingService.GetBillsByTenantAsync(tenant.Id)).Take(6).ToList(),
                    RecentPayments = await _paymentService.GetPaymentsByTenantAsync(tenant.Id, 5)
                };

                var bed = tenant.BedId == null ? null : await _bedService.GetBedByIdAsync(tenant.BedId.Value);
                if (bed != null)
                {
                    model.Room = await _roomService.GetRoomByIdAsync(bed.RoomId);
                    model.Plan = await _roomPlanService.GetPlanByRoomIdAsync(bed.RoomId);
                    model.BedInfoJson = await _roomPlanService.GetBedInfoJsonAsync(bed.RoomId, false, new List<int> { bed.Id });

                    var roomBedIds = (await _bedService.GetBedsByRoomAsync(bed.RoomId)).Select(b => b.Id).ToList();
                    model.RoommateNames = allTenants
                        .Where(t => t.Id != tenant.Id && t.Status == TenantStatus.Active &&
                            t.BedId != null && roomBedIds.Contains(t.BedId.Value))
                        .Select(t => t.FirstName)
                        .ToList();
                }

                models.Add(model);
            }

            ViewBag.Notices = await _noticeService.GetNoticesAsync(null, 3);
            ViewBag.Notifications = await _notificationService.GetNotificationsAsync(User.GetUserId(), 5);
            ViewBag.Setting = await _settingService.GetSettingAsync();
            return View(models);
        }

        // BILLS: all monthly bills
        public async Task<IActionResult> Bills(int? tenantId)
        {
            var tenants = await MyTenantsAsync();
            var bills = new List<Bill>();

            foreach (var tenant in tenants.Where(t => tenantId == null || t.Id == tenantId))
            {
                bills.AddRange(await _billingService.GetBillsByTenantAsync(tenant.Id));
            }

            ViewBag.Tenants = tenants;
            ViewBag.TenantId = tenantId;
            return View(bills.OrderByDescending(b => b.Year).ThenByDescending(b => b.Month).ToList());
        }

        // BILL: one bill with the computation (same page as the staff sees)
        public async Task<IActionResult> Bill(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null || !await CanViewAsync(bill.TenantId))
            {
                return NotFound();
            }

            var tenant = await _tenantService.GetTenantByIdAsync(bill.TenantId);
            ViewBag.Tenant = tenant;
            ViewBag.Payments = await _paymentService.GetPaymentsByBillAsync(bill.Id);
            ViewBag.BedName = await _bedService.GetBedNameAsync(tenant?.BedId ?? await _tenantService.GetLastBedIdAsync(bill.TenantId));
            ViewBag.Setting = await _settingService.GetSettingAsync();
            return View("~/Views/Bills/Details.cshtml", bill);
        }

        // STATEMENT: all charges and payments with a running balance
        public async Task<IActionResult> Ledger(int id)
        {
            if (!await CanViewAsync(id))
            {
                return NotFound();
            }

            ViewBag.Tenant = await _tenantService.GetTenantByIdAsync(id);
            ViewBag.Setting = await _settingService.GetSettingAsync();
            return View("~/Views/Tenants/Ledger.cshtml", await _billingService.GetLedgerAsync(id));
        }

        // RECEIPTS: all payments
        public async Task<IActionResult> Receipts(int? tenantId)
        {
            var tenants = await MyTenantsAsync();
            var payments = new List<Payment>();

            foreach (var tenant in tenants.Where(t => tenantId == null || t.Id == tenantId))
            {
                payments.AddRange(await _paymentService.GetPaymentsByTenantAsync(tenant.Id));
            }

            ViewBag.Tenants = tenants;
            ViewBag.TenantId = tenantId;
            return View(payments.OrderByDescending(p => p.PaymentDate).ToList());
        }

        // RECEIPT: one printable receipt
        public async Task<IActionResult> Receipt(int id)
        {
            var payment = await _paymentService.GetPaymentByIdAsync(id);
            if (payment == null || !await CanViewAsync(payment.TenantId))
            {
                return NotFound();
            }

            var tenant = await _tenantService.GetTenantByIdAsync(payment.TenantId);
            ViewBag.Tenant = tenant;
            ViewBag.Bill = payment.BillId == null ? null : await _billingService.GetBillByIdAsync(payment.BillId.Value);
            ViewBag.BedName = await _bedService.GetBedNameAsync(tenant?.BedId ?? await _tenantService.GetLastBedIdAsync(payment.TenantId));
            ViewBag.Setting = await _settingService.GetSettingAsync();
            ViewBag.ReceivedBy = payment.ReceivedByUserId == null
                ? "-"
                : (await _userService.GetUserNamesAsync()).GetValueOrDefault(payment.ReceivedByUserId.Value, "-");
            return View("~/Views/Payments/Receipt.cshtml", payment);
        }

        // A tenant sees their own record. A parent/guardian sees their children's records.
        private async Task<List<Tenant>> MyTenantsAsync()
        {
            return await _tenantService.GetTenantsForUserAsync(User.GetUserId(), User.IsInRole(Roles.Guardian));
        }

        private async Task<bool> CanViewAsync(int tenantId)
        {
            return (await MyTenantsAsync()).Any(t => t.Id == tenantId);
        }
    }
}
