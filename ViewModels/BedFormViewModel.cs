using System.ComponentModel.DataAnnotations;

namespace BoardMate.ViewModels
{
    public class BedFormViewModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a room.")]
        [Display(Name = "Room")]
        public int RoomId { get; set; }

        [Required(ErrorMessage = "Bed label is required.")]
        [StringLength(30)]
        [Display(Name = "Bed Label")]
        public string BedLabel { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Bed Type")]
        public string BedType { get; set; } = "Single";

        [Range(0, 100000)]
        [Display(Name = "Monthly Rate")]
        public decimal MonthlyRate { get; set; }

        // Shown on the Edit page only
        public string Status { get; set; } = string.Empty;
    }
}
