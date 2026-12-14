using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    // The drawing of a room made in the Room Plan Designer.
    // Shapes (walls, beds, niches, cabinets...) are saved as JSON by wwwroot/js/roomplan.js.
    // All sizes are in centimeters.
    public class RoomPlan
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public int WidthCm { get; set; } = 400;
        public int LengthCm { get; set; } = 500;

        [Required]
        public string ShapesJson { get; set; } = "[]";

        // The account that last saved the drawing
        public int? UpdatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
