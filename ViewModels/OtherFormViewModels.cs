using System.ComponentModel.DataAnnotations;

namespace BoardMate.ViewModels
{
    public class NoticeFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Message is required.")]
        public string Message { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = "Announcement";

        [Display(Name = "Pin to top")]
        public bool IsPinned { get; set; }

        // Create page only: also alert all active tenants and their parents/guardians
        public bool NotifyTenants { get; set; } = true;
    }

    public class SettingFormViewModel
    {
        [Required(ErrorMessage = "Boarding house name is required.")]
        [StringLength(100)]
        [Display(Name = "Boarding House Name")]
        public string BoardingHouseName { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(100)]
        [Display(Name = "Owner Name")]
        public string? OwnerName { get; set; }

        [StringLength(12, ErrorMessage = "Contact number must not exceed 12 digits.")]
        [RegularExpression(@"^\d{1,12}$", ErrorMessage = "Contact number must contain digits only and not exceed 12 digits.")]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }

        [Range(0, 1000)]
        [Display(Name = "Electric Rate per kWh")]
        public decimal ElectricRate { get; set; }

        [Range(0, 1000)]
        [Display(Name = "Water Rate per cu. m.")]
        public decimal WaterRate { get; set; }

        [Range(1, 28)]
        [Display(Name = "Due Day (next month)")]
        public int DueDay { get; set; } = 5;

        [Range(0, 10000)]
        [Display(Name = "Late Fee")]
        public decimal LateFee { get; set; }

        [StringLength(20)]
        public string? Curfew { get; set; }

        [StringLength(1000)]
        [Display(Name = "House Rules (short)")]
        public string? HouseRules { get; set; }
    }

    // The room plan designer posts the drawing as JSON
    public class RoomPlanFormViewModel
    {
        public int RoomId { get; set; }
        public int WidthCm { get; set; } = 400;
        public int LengthCm { get; set; } = 500;
        public string ShapesJson { get; set; } = "[]";
    }
}
