using System.ComponentModel.DataAnnotations;
using BoardMate.Models;

namespace BoardMate.ViewModels
{
    public class PaymentFormViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please select a tenant.")]
        [Display(Name = "Tenant")]
        public int TenantId { get; set; }

        [Required]
        [Display(Name = "Payment For")]
        public string PaymentFor { get; set; } = "Monthly Bill";

        [Range(0.01, 1000000, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Payment Date")]
        public DateTime PaymentDate { get; set; } = DateTime.Today;

        [Required]
        [Display(Name = "Payment Method")]
        public string Method { get; set; } = "Cash";

        [StringLength(50)]
        [Display(Name = "Reference No.")]
        public string? ReferenceNumber { get; set; }

        [StringLength(200)]
        public string? Remarks { get; set; }
    }

    public class PaymentListViewModel
    {
        public List<Payment> Payments { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
        public int? Year { get; set; }
        public int? Month { get; set; }
        public string? Method { get; set; }

        // Tenant id -> full name
        public Dictionary<int, string> TenantNames { get; set; } = new();

        public decimal TotalAmount { get; set; }

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalPayments { get; set; }
    }
}
