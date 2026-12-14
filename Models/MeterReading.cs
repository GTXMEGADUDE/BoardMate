using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class MeterReading
    {
        public int Id { get; set; }

        [Display(Name = "Room")]
        public int RoomId { get; set; }

        public int Year { get; set; }
        public int Month { get; set; }

        [Display(Name = "Reading Date")]
        public DateTime ReadingDate { get; set; }

        public decimal ElectricPrevious { get; set; }
        public decimal ElectricCurrent { get; set; }
        public decimal ElectricRate { get; set; }

        public decimal WaterPrevious { get; set; }
        public decimal WaterCurrent { get; set; }
        public decimal WaterRate { get; set; }

        // The account that recorded the reading
        [Display(Name = "Recorded By")]
        public int? RecordedByUserId { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Not saved in the database: computed from the readings
        public decimal ElectricConsumption => ElectricCurrent - ElectricPrevious;
        public decimal ElectricCost => Math.Round(ElectricConsumption * ElectricRate, 2);
        public decimal WaterConsumption => WaterCurrent - WaterPrevious;
        public decimal WaterCost => Math.Round(WaterConsumption * WaterRate, 2);
        public decimal TotalCost => ElectricCost + WaterCost;

        public string PeriodName =>
            Year >= 1 && Month >= 1 && Month <= 12 ? new DateTime(Year, Month, 1).ToString("MMMM yyyy") : string.Empty;
    }
}
