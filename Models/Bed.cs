using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class Bed
    {
        public int Id { get; set; }

        [Display(Name = "Room")]
        public int RoomId { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Bed Label")]
        public string BedLabel { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        [Display(Name = "Bed Type")]
        public string BedType { get; set; } = "Single";

        [Display(Name = "Monthly Rate")]
        public decimal MonthlyRate { get; set; }

        // Available, Reserved or Occupied. Changed by move-in, reservation, transfer and move-out.
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = BedStatus.Available;

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public static readonly string[] Types =
            { "Single", "Double Deck (Lower)", "Double Deck (Upper)", "Foam / Floor Bed" };
    }
}
