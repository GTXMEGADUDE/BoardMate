using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Room Number")]
        public string RoomNumber { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Floor { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Room Type")]
        public string RoomType { get; set; } = "Bed Space";

        [Required]
        [StringLength(10)]
        [Display(Name = "For")]
        public string Gender { get; set; } = "Mixed";

        [Range(1, 20)]
        public int Capacity { get; set; }

        [Display(Name = "Monthly Rate per Bed")]
        public decimal MonthlyRate { get; set; }

        public bool WifiIncluded { get; set; }
        public bool WaterIncluded { get; set; }
        public bool ElectricityIncluded { get; set; }

        [StringLength(200)]
        [Display(Name = "Other Inclusions")]
        public string? OtherInclusions { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Not saved in the database: a readable list such as "Wi-Fi, Water"
        public string Inclusions
        {
            get
            {
                var list = new List<string>();
                if (WifiIncluded) list.Add("Wi-Fi");
                if (WaterIncluded) list.Add("Water");
                if (ElectricityIncluded) list.Add("Electricity");
                if (!string.IsNullOrWhiteSpace(OtherInclusions)) list.Add(OtherInclusions);
                return list.Count == 0 ? "None" : string.Join(", ", list);
            }
        }
    }
}
