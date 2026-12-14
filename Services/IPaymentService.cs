using BoardMate.Models;

namespace BoardMate.Services
{
    public interface IPaymentService
    {
        Task<List<Payment>> GetPaymentsAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm,
            int page,
            int pageSize);

        Task<int> GetTotalPaymentsAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm);

        Task<decimal> GetTotalAmountAsync(
            int? year,
            int? month,
            string? method,
            string searchTerm);

        Task<Payment?> GetPaymentByIdAsync(int id);
        Task<List<Payment>> GetPaymentsByTenantAsync(int tenantId, int? take = null);
        Task<List<Payment>> GetPaymentsByBillAsync(int billId);

        // Returns an error message, or null when the payment was saved
        Task<string?> RecordPaymentAsync(Payment payment);

        // Cancels a payment entered by mistake. Returns an error message, or null.
        Task<string?> VoidPaymentAsync(int id);
    }
}
