using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public interface IBillingService
    {
        Task<List<Bill>> GetBillsAsync(
            int? year,
            int? month,
            string? status,
            string searchTerm);

        Task<Bill?> GetBillByIdAsync(int id);
        Task<List<Bill>> GetBillsByTenantAsync(int tenantId);

        // The newest bill that was not carried over. Payments are applied to this bill.
        Task<Bill?> GetLatestOpenBillAsync(int tenantId);

        Task<decimal> GetOutstandingBalanceAsync(int tenantId);

        // Tenant id -> unpaid balance
        Task<Dictionary<int, decimal>> GetOutstandingBalancesAsync();

        // Bills that still have something to pay
        Task<List<Bill>> GetOpenBillsWithBalanceAsync();

        // Months that already have bills, with the number of bills
        Task<List<ChartItem>> GetBilledPeriodsAsync();

        // How a room's meter reading is shared by its occupants
        Task<List<ReadingShareRow>> GetReadingSharesAsync(MeterReading reading);

        // Creates the bill of every tenant who stayed at least one day in the month.
        // Returns how many bills were created. Problems are added to the messages list.
        Task<int> GenerateMonthlyBillsAsync(
            int year,
            int month,
            DateTime generatedOn,
            List<string> messages);

        // The leaving tenant's share of the room's utilities.
        // With calculate = false, only the information for the move-out form is filled in.
        Task<MoveOutUtilities> GetMoveOutUtilitiesAsync(MoveOutViewModel model, bool calculate);

        // Final bill when a tenant moves out. The deposit is applied to it.
        Task<Bill> CreateFinalBillAsync(
            Tenant tenant,
            MoveOutViewModel model,
            MoveOutUtilities utilities,
            int processedByUserId);

        Task UpdateBillAsync(Bill bill);

        // Returns an error message, or null when the bill was deleted
        Task<string?> DeleteBillAsync(int id);

        // Returns how many accounts received the reminder
        Task<int> SendReminderAsync(int billId);

        Task<List<LedgerEntry>> GetLedgerAsync(int tenantId);
    }
}
