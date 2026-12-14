using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;

namespace BoardMate.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _context;
        private readonly IBillingService _billingService;
        private readonly INotificationService _notificationService;

        public PaymentService(
            AppDbContext context,
            IBillingService billingService,
            INotificationService notificationService)
        {
            _context = context;
            _billingService = billingService;
            _notificationService = notificationService;
        }

        // The receipt number uses the payment's id, so it is set after the first save
        public static string TemporaryReceiptNumber() => "TMP-" + Guid.NewGuid().ToString("N");

        public static string FormatReceiptNumber(Payment payment) =>
            $"OR-{payment.PaymentDate:yyyy}-{payment.Id:00000}";

        // Payments matching the filters (used by the list, the count and the total)
        private async Task<IQueryable<Payment>> FilterAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm)
        {
            var query = _context.Payments.AsNoTracking();

            if (year.HasValue)
            {
                query = query.Where(p => p.PaymentDate.Year == year.Value);
            }

            if (month.HasValue)
            {
                query = query.Where(p => p.PaymentDate.Month == month.Value);
            }

            if (!string.IsNullOrWhiteSpace(method))
            {
                query = query.Where(p => p.Method == method);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var tenantIds = await _context.Tenants
                    .Where(t => (t.FirstName + " " + t.LastName).Contains(searchTerm))
                    .Select(t => t.Id)
                    .ToListAsync();

                query = query.Where(p =>
                    tenantIds.Contains(p.TenantId) ||
                    p.ReceiptNumber.Contains(searchTerm) ||
                    (p.ReferenceNumber != null && p.ReferenceNumber.Contains(searchTerm)));
            }

            return query;
        }

        // READ: Payments with search and pagination
        public async Task<List<Payment>> GetPaymentsAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm,
            int page,
            int pageSize)
        {
            var query = await FilterAsync(year, month, method, searchTerm);

            return await query
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<int> GetTotalPaymentsAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm)
        {
            var query = await FilterAsync(year, month, method, searchTerm);
            return await query.CountAsync();
        }

        public async Task<decimal> GetTotalAmountAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm)
        {
            var query = await FilterAsync(year, month, method, searchTerm);
            return await query.SumAsync(p => p.Amount);
        }

        public async Task<Payment?> GetPaymentByIdAsync(int id)
        {
            return await _context.Payments
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<List<Payment>> GetPaymentsByTenantAsync(int tenantId, int? take = null)
        {
            var query = _context.Payments.AsNoTracking()
                .Where(p => p.TenantId == tenantId)
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.Id)
                .AsQueryable();

            if (take.HasValue)
            {
                query = query.Take(take.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<List<Payment>> GetPaymentsByBillAsync(int billId)
        {
            return await _context.Payments.AsNoTracking()
                .Where(p => p.BillId == billId)
                .OrderBy(p => p.PaymentDate)
                .ToListAsync();
        }

        // CREATE
        public async Task<string?> RecordPaymentAsync(Payment payment)
        {
            var tenant = await _context.Tenants.FindAsync(payment.TenantId);
            if (tenant == null)
            {
                return "Tenant not found.";
            }

            if (payment.Method != "Cash" && string.IsNullOrWhiteSpace(payment.ReferenceNumber))
            {
                return $"Please enter the {payment.Method} reference number.";
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            if (payment.PaymentFor == "Deposit")
            {
                decimal remaining = tenant.DepositRequired - tenant.DepositPaid;
                if (tenant.DepositRequired > 0 && payment.Amount > remaining)
                {
                    return $"The remaining deposit is only ₱{Math.Max(0, remaining):N2}.";
                }

                payment.BillId = null;
                tenant.DepositPaid += payment.Amount;
            }
            else
            {
                var bill = await _billingService.GetLatestOpenBillAsync(tenant.Id);
                if (bill == null || bill.Balance <= 0)
                {
                    return "This tenant has no unpaid bill.";
                }

                if (payment.Amount > bill.Balance)
                {
                    return $"The amount is more than the balance of ₱{bill.Balance:N2}.";
                }

                payment.BillId = bill.Id;
                bill.AmountPaid += payment.Amount;
            }

            payment.ReceiptNumber = TemporaryReceiptNumber();
            payment.CreatedAt = DateTime.UtcNow;
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            payment.ReceiptNumber = FormatReceiptNumber(payment);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _notificationService.SendToTenantAsync(tenant,
                "Payment received",
                $"We received ₱{payment.Amount:N2} ({payment.Method}) for {payment.PaymentFor.ToLower()}. Receipt {payment.ReceiptNumber}.",
                $"/Portal/Receipt/{payment.Id}",
                payment.PaymentDate.Date == DateTime.Today ? DateTime.Now : payment.PaymentDate);

            return null;
        }

        // DELETE (void)
        public async Task<string?> VoidPaymentAsync(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment == null)
            {
                return "Payment not found.";
            }

            if (payment.BillId != null)
            {
                var bill = await _context.Bills.FindAsync(payment.BillId.Value);
                if (bill != null)
                {
                    if (bill.IsCarriedOver)
                    {
                        return "This payment cannot be voided because its bill was already carried over to a newer bill.";
                    }

                    bill.AmountPaid -= payment.Amount;
                }
            }
            else if (payment.PaymentFor == "Deposit")
            {
                var tenant = await _context.Tenants.FindAsync(payment.TenantId);
                if (tenant != null)
                {
                    tenant.DepositPaid -= payment.Amount;
                }
            }

            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();

            await _notificationService.ClearLinkAsync($"/Portal/Receipt/{id}");
            return null;
        }
    }
}
