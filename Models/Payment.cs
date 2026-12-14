using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class Payment
    {
        public int Id { get; set; }

        [Required]
        [StringLength(40)]
        [Display(Name = "Receipt No.")]
        public string ReceiptNumber { get; set; } = string.Empty;

        public int TenantId { get; set; }

        // Empty for deposit payments
        public int? BillId { get; set; }

        // Monthly Bill, Deposit or Deposit Applied
        [Required]
        [StringLength(30)]
        [Display(Name = "Payment For")]
        public string PaymentFor { get; set; } = "Monthly Bill";

        public decimal Amount { get; set; }

        [Display(Name = "Payment Date")]
        public DateTime PaymentDate { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Payment Method")]
        public string Method { get; set; } = "Cash";

        [StringLength(50)]
        [Display(Name = "Reference No.")]
        public string? ReferenceNumber { get; set; }

        // The account that received the payment
        [Display(Name = "Received By")]
        public int? ReceivedByUserId { get; set; }

        [StringLength(200)]
        public string? Remarks { get; set; }

        public DateTime CreatedAt { get; set; }

        public static readonly string[] PaymentForOptions = { "Monthly Bill", "Deposit" };
    }
}
