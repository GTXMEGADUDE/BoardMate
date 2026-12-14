using System.ComponentModel.DataAnnotations;

namespace BoardMate.ViewModels
{
    public class MeterReadingFormViewModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a room.")]
        [Display(Name = "Room")]
        public int RoomId { get; set; }

        [Range(2000, 2100)]
        public int Year { get; set; } = DateTime.Today.Year;

        [Range(1, 12)]
        [Display(Name = "Billing Month")]
        public int Month { get; set; } = DateTime.Today.Month;

        [DataType(DataType.Date)]
        [Display(Name = "Reading Date")]
        public DateTime ReadingDate { get; set; } = DateTime.Today;

        [Range(0, 9999999)]
        [Display(Name = "Previous Reading (kWh)")]
        public decimal ElectricPrevious { get; set; }

        [Range(0, 9999999)]
        [Display(Name = "Current Reading (kWh)")]
        public decimal ElectricCurrent { get; set; }

        [Range(0, 1000)]
        [Display(Name = "Rate per kWh")]
        public decimal ElectricRate { get; set; }

        [Range(0, 9999999)]
        [Display(Name = "Previous Reading (cu. m.)")]
        public decimal WaterPrevious { get; set; }

        [Range(0, 9999999)]
        [Display(Name = "Current Reading (cu. m.)")]
        public decimal WaterCurrent { get; set; }

        [Range(0, 1000)]
        [Display(Name = "Rate per cu. m.")]
        public decimal WaterRate { get; set; }

        public string PeriodName =>
            Month >= 1 && Month <= 12 && Year >= 1 ? new DateTime(Year, Month, 1).ToString("MMMM yyyy") : string.Empty;
    }

    // One occupant's share of a room's meter reading
    public class ReadingShareRow
    {
        public string TenantName { get; set; } = string.Empty;
        public int Days { get; set; }
        public decimal Share { get; set; }
        public decimal ElectricAmount { get; set; }
        public decimal WaterAmount { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}
