using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class PaymentsController : Controller
    {
        private readonly IPaymentService _paymentService;
        private readonly ITenantService _tenantService;
        private readonly IBillingService _billingService;
        private readonly IBedService _bedService;
        private readonly ISettingService _settingService;
        private readonly IUserService _userService;

        public PaymentsController(
            IPaymentService paymentService,
            ITenantService tenantService,
            IBillingService billingService,
            IBedService bedService,
            ISettingService settingService,
            IUserService userService)
        {
            _paymentService = paymentService;
            _tenantService = tenantService;
            _billingService = billingService;
            _bedService = bedService;
            _settingService = settingService;
            _userService = userService;
        }

        // READ: Display payments with search and pagination
        public async Task<IActionResult> Index(
            string searchTerm,
            int? year,
            int? month,
            string? method,
            int page = 1)
        {
            const int pageSize = 15;
            if (page < 1)
            {
                page = 1;
            }

            string search = searchTerm ?? string.Empty;
            var totalPayments = await _paymentService.GetTotalPaymentsAsync(year, month, method, search);
            var tenants = await _tenantService.GetAllTenantsAsync();

            var viewModel = new PaymentListViewModel
            {
                Payments = await _paymentService.GetPaymentsAsync(year, month, method, search, page, pageSize),
                SearchTerm = search,
                Year = year,
                Month = month,
                Method = method,
                TenantNames = tenants.ToDictionary(t => t.Id, t => t.FullName),
                TotalAmount = await _paymentService.GetTotalAmountAsync(year, month, method, search),
                CurrentPage = page,
                PageSize = pageSize,
                TotalPayments = totalPayments,
                TotalPages = (int)Math.Ceiling(totalPayments / (double)pageSize)
            };
            return View(viewModel);
        }

        // RECEIPT: Printable official receipt
        public async Task<IActionResult> Receipt(int id)
        {
            var payment = await _paymentService.GetPaymentByIdAsync(id);
            if (payment == null)
            {
                return NotFound();
            }

            await LoadReceiptAsync(payment);
            return View(payment);
        }

        // CREATE: Display the form
        [HttpGet]
        public async Task<IActionResult> Create(int? tenantId, string? paymentFor)
        {
            var model = new PaymentFormViewModel
            {
                TenantId = tenantId ?? 0,
                PaymentFor = paymentFor == "Deposit" ? "Deposit" : "Monthly Bill"
            };

            if (tenantId != null)
            {
                var tenant = await _tenantService.GetTenantByIdAsync(tenantId.Value);
                if (tenant != null)
                {
                    model.Amount = model.PaymentFor == "Deposit"
                        ? Math.Max(0, tenant.DepositRequired - tenant.DepositPaid)
                        : await _billingService.GetOutstandingBalanceAsync(tenant.Id);
                }
            }

            await LoadListsAsync(model.TenantId);
            return View(model);
        }

        // CREATE: Save the payment and show the receipt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentFormViewModel model)
        {
            if (model.PaymentDate.Date > DateTime.Today)
            {
                ModelState.AddModelError("PaymentDate", "The payment date cannot be in the future.");
            }

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(model.TenantId);
                return View(model);
            }

            var payment = new Payment
            {
                TenantId = model.TenantId,
                PaymentFor = model.PaymentFor,
                Amount = model.Amount,
                PaymentDate = model.PaymentDate.Date,
                Method = model.Method,
                ReferenceNumber = model.ReferenceNumber,
                Remarks = model.Remarks,
                ReceivedByUserId = User.GetUserId()
            };

            string? error = await _paymentService.RecordPaymentAsync(payment);
            if (error != null)
            {
                ModelState.AddModelError("Amount", error);
                await LoadListsAsync(model.TenantId);
                return View(model);
            }

            TempData["SuccessMessage"] = $"Payment of ₱{payment.Amount:N2} was recorded. Receipt {payment.ReceiptNumber}.";
            return RedirectToAction(nameof(Receipt), new { id = payment.Id });
        }

        // DELETE (VOID): Display confirmation
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var payment = await _paymentService.GetPaymentByIdAsync(id);
            if (payment == null)
            {
                return NotFound();
            }

            await LoadReceiptAsync(payment);
            return View(payment);
        }

        // DELETE (VOID): Cancel the payment
        [Authorize(Roles = Roles.Owner)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var payment = await _paymentService.GetPaymentByIdAsync(id);
            if (payment == null)
            {
                return NotFound();
            }

            string receiptNumber = payment.ReceiptNumber;
            string? error = await _paymentService.VoidPaymentAsync(id);

            if (error != null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Receipt), new { id });
            }

            TempData["SuccessMessage"] = $"Payment {receiptNumber} was voided.";
            return RedirectToAction(nameof(Index));
        }

        // Used by the form: the balance and deposit of the selected tenant
        [HttpGet]
        public async Task<IActionResult> TenantBalance(int tenantId)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(tenantId);
            if (tenant == null)
            {
                return NotFound();
            }

            var bill = await _billingService.GetLatestOpenBillAsync(tenantId);
            return Json(new
            {
                balance = await _billingService.GetOutstandingBalanceAsync(tenantId),
                bill = bill == null || bill.Balance <= 0 ? null : $"{bill.BillNumber} ({bill.PeriodName}), due {bill.DueDate:MMM d, yyyy}",
                depositRequired = tenant.DepositRequired,
                depositPaid = tenant.DepositPaid
            });
        }

        private async Task LoadReceiptAsync(Payment payment)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(payment.TenantId);
            ViewBag.Tenant = tenant;
            ViewBag.Bill = payment.BillId == null ? null : await _billingService.GetBillByIdAsync(payment.BillId.Value);
            ViewBag.BedName = await _bedService.GetBedNameAsync(tenant?.BedId ?? await _tenantService.GetLastBedIdAsync(payment.TenantId));
            ViewBag.Setting = await _settingService.GetSettingAsync();
            ViewBag.ReceivedBy = payment.ReceivedByUserId == null
                ? "-"
                : (await _userService.GetUserNamesAsync()).GetValueOrDefault(payment.ReceivedByUserId.Value, "-");
        }

        private async Task LoadListsAsync(int selectedTenantId)
        {
            var balances = await _billingService.GetOutstandingBalancesAsync();
            var tenants = (await _tenantService.GetAllTenantsAsync())
                .Where(t => t.Status == TenantStatus.Active || t.Status == TenantStatus.Reserved ||
                    balances.GetValueOrDefault(t.Id) > 0)
                .Select(t => new { t.Id, Name = $"{t.LastName}, {t.FirstName} ({t.Status})" });

            ViewBag.TenantList = new SelectList(tenants, "Id", "Name", selectedTenantId);
            ViewBag.MethodList = new SelectList(PaymentMethods.All);
            ViewBag.PaymentForList = new SelectList(Payment.PaymentForOptions);
        }
    }
}
