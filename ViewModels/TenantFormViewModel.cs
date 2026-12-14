using System.ComponentModel.DataAnnotations;

namespace BoardMate.ViewModels
{
    public class TenantFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select male or female.")]
        public string Sex { get; set; } = string.Empty;

        [StringLength(12, ErrorMessage = "Contact number must not exceed 12 digits.")]
        [RegularExpression(@"^\d{1,12}$", ErrorMessage = "Contact number must contain digits only and not exceed 12 digits.")]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }

        [RegularExpression(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", ErrorMessage = "Please enter a valid email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(200)]
        [Display(Name = "Home Address")]
        public string? HomeAddress { get; set; }

        [Required]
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

        [StringLength(12, ErrorMessage = "Contact number must not exceed 12 digits.")]
        [RegularExpression(@"^\d{1,12}$", ErrorMessage = "Contact number must contain digits only and not exceed 12 digits.")]
        [Display(Name = "Guardian Contact")]
        public string? GuardianContact { get; set; }

        [Range(0, 100000)]
        [Display(Name = "Required Deposit")]
        public decimal DepositRequired { get; set; }

        [Range(0, 10000)]
        [Display(Name = "Monthly Appliance Fee")]
        public decimal ApplianceFee { get; set; }

        [StringLength(100)]
        [Display(Name = "Appliances")]
        public string? ApplianceNotes { get; set; }

        [Display(Name = "Tenant Login Account")]
        public int? UserId { get; set; }

        [Display(Name = "Parent / Guardian Login Account")]
        public int? GuardianUserId { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        // ---------- Create page only

        [Display(Name = "Bed")]
        public int? BedId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Move-in Date")]
        public DateTime MoveInDate { get; set; } = DateTime.Today;

        // true = reserve the bed, false = move in now
        public bool IsReservation { get; set; }

        // ---------- Edit page only (shown, not edited)

        public string BedName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
