using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class Tenant
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        // Male or Female. Checked against the room's "For" (Male, Female or Mixed).
        [Required]
        [StringLength(10)]
        public string Sex { get; set; } = string.Empty;

        [StringLength(30)]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(200)]
        [Display(Name = "Home Address")]
        public string? HomeAddress { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Tenant Type")]
        public string TenantType { get; set; } = "Student";

        [StringLength(100)]
        [Display(Name = "School / Workplace")]
        public string? School { get; set; }

        [StringLength(100)]
        [Display(Name = "Course / Occupation")]
        public string? Course { get; set; }

        [StringLength(100)]
        [Display(Name = "Guardian Name")]
        public string? GuardianName { get; set; }

        [StringLength(50)]
        [Display(Name = "Relationship")]
        public string? GuardianRelationship { get; set; }

        [StringLength(30)]
        [Display(Name = "Guardian Contact")]
        public string? GuardianContact { get; set; }

        // The bed the tenant is living in or has reserved (empty after moving out)
        [Display(Name = "Bed")]
        public int? BedId { get; set; }

        [Display(Name = "Move-in Date")]
        public DateTime MoveInDate { get; set; }

        [Display(Name = "Move-out Date")]
        public DateTime? MoveOutDate { get; set; }

        [Display(Name = "Required Deposit")]
        public decimal DepositRequired { get; set; }

        [Display(Name = "Deposit Paid")]
        public decimal DepositPaid { get; set; }

        [Display(Name = "Monthly Appliance Fee")]
        public decimal ApplianceFee { get; set; }

        [StringLength(100)]
        [Display(Name = "Appliances")]
        public string? ApplianceNotes { get; set; }

        // Reserved, Active, Moved Out or Cancelled
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = TenantStatus.Active;

        public bool IsArchived { get; set; }

        // Login accounts of the tenant and of the parent/guardian
        public int? UserId { get; set; }
        public int? GuardianUserId { get; set; }

        // Filled in when the tenant moves out
        [Display(Name = "Deposit Applied to Balance")]
        public decimal DepositApplied { get; set; }

        [Display(Name = "Deposit Refund")]
        public decimal DepositRefund { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Not saved in the database
        public string FullName => $"{FirstName} {LastName}";
    }
}
