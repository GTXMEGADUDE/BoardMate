using System.ComponentModel.DataAnnotations;
using BoardMate.Models;

namespace BoardMate.ViewModels
{
    public class BillListViewModel
    {
        public List<Bill> Bills { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
        public int? Year { get; set; }
        public int? Month { get; set; }
        public string? Status { get; set; }

        // Tenant id -> full name
        public Dictionary<int, string> TenantNames { get; set; } = new();

        public decimal TotalAmount { get; set; }
        public decimal TotalUnpaid { get; set; }

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalBills { get; set; }
    }

    // Only these fields of a bill can be changed by hand
    public class BillEditViewModel
    {
        public int Id { get; set; }

        [Range(0, 100000)]
        [Display(Name = "Other Charges")]
        public decimal OtherCharges { get; set; }

        [StringLength(200)]
        [Display(Name = "Description")]
        public string? OtherChargesDescription { get; set; }

        [Range(0, 100000)]
        [Display(Name = "Late Fee")]
        public decimal LateFee { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; }

        // Shown on the page, not submitted
        public string BillNumber { get; set; } = string.Empty;
        public string TenantName { get; set; } = string.Empty;
        public string PeriodName { get; set; } = string.Empty;
        public decimal RentAmount { get; set; }
        public decimal Utilities { get; set; }
        public decimal PreviousBalance { get; set; }
        public decimal AmountPaid { get; set; }
    }
}
