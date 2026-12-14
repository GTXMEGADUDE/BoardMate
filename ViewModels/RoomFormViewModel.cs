using System.ComponentModel.DataAnnotations;

namespace BoardMate.ViewModels
{
    public class RoomFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Room number is required.")]
        [StringLength(20)]
        [Display(Name = "Room Number")]
        public string RoomNumber { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Floor { get; set; }

        [Required]
        [Display(Name = "Room Type")]
        public string RoomType { get; set; } = "Bed Space";

        [Required]
        [Display(Name = "For")]
        public string Gender { get; set; } = "Mixed";

        [Range(1, 20, ErrorMessage = "Capacity must be between 1 and 20.")]
        [Display(Name = "Capacity (persons)")]
        public int Capacity { get; set; } = 4;

        [Range(0, 100000)]
        [Display(Name = "Monthly Rate per Bed")]
        public decimal MonthlyRate { get; set; }

        [Display(Name = "Wi-Fi")]
        public bool WifiIncluded { get; set; }

        [Display(Name = "Water (not billed separately)")]
        public bool WaterIncluded { get; set; }

        [Display(Name = "Electricity (not billed separately)")]
        public bool ElectricityIncluded { get; set; }

        [StringLength(200)]
        [Display(Name = "Other Inclusions")]
        public string? OtherInclusions { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        // Create page only: also create one bed per person of capacity
        [Display(Name = "Create the beds automatically")]
        public bool CreateBeds { get; set; } = true;
    }
}
