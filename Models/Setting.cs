using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    // One row with the boarding house details, default rates, due day and late fee
    public class Setting
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string BoardingHouseName { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? OwnerName { get; set; }

        [StringLength(30)]
        public string? ContactNumber { get; set; }

        public decimal ElectricRate { get; set; }
        public decimal WaterRate { get; set; }

        // Bills are due on this day of the following month
        public int DueDay { get; set; } = 5;

        public decimal LateFee { get; set; }

        [StringLength(20)]
        public string? Curfew { get; set; }

        [StringLength(1000)]
        public string? HouseRules { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
