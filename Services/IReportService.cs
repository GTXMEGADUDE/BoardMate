using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public interface IReportService
    {
        Task<DashboardViewModel> GetDashboardAsync();
        Task<List<int>> GetReportYearsAsync();
        Task<List<IncomeReportRow>> GetIncomeReportAsync(int year);
        Task<List<OccupancyReportRow>> GetOccupancyReportAsync();
        Task<List<MonthlyOccupancyRow>> GetMonthlyOccupancyAsync(int year);
        Task<List<Payment>> GetCollectionsAsync(int year, int? month);
        Task<List<BalanceReportRow>> GetBalancesReportAsync();
    }
}
