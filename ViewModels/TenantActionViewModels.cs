using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BoardMate.ViewModels
{
    public class TransferViewModel
    {
        public int TenantId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string CurrentBed { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select the new bed.")]
        [Display(Name = "New Bed")]
        public int NewBedId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Transfer Date")]
        public DateTime TransferDate { get; set; } = DateTime.Today;

        [StringLength(200)]
        public string? Reason { get; set; }
    }

    public class MoveOutViewModel
    {
        public int TenantId { get; set; }

        // Shown on the page, not submitted
        public string TenantName { get; set; } = string.Empty;
        public string BedName { get; set; } = string.Empty;
        public DateTime MoveInDate { get; set; }
        public decimal DepositPaid { get; set; }
        public decimal OutstandingBalance { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Move-out Date")]
        public DateTime MoveOutDate { get; set; } = DateTime.Today;

        // Meter readings taken on move-out day (used when the room has an earlier reading)
        [Range(0, 9999999)]
        [Display(Name = "Electric Meter Today (kWh)")]
        public decimal? ElectricReadingToday { get; set; }

        [Range(0, 9999999)]
        [Display(Name = "Water Meter Today (cu. m.)")]
        public decimal? WaterReadingToday { get; set; }

        // Typed by hand only when the room has no earlier meter reading
        [Range(0, 100000)]
        [Display(Name = "Final Electricity Charge")]
        public decimal FinalElectricCharge { get; set; }

        [Range(0, 100000)]
        [Display(Name = "Final Water Charge")]
        public decimal FinalWaterCharge { get; set; }

        // How the utilities are computed (shown on the page, not submitted)
        [ValidateNever]
        public MoveOutUtilities Utilities { get; set; } = new();

        [Range(0, 100000)]
        [Display(Name = "Damage / Other Charges")]
        public decimal DamageCharges { get; set; }

        [StringLength(200)]
        [Display(Name = "Damage / Other Charges Notes")]
        public string? DamageNotes { get; set; }
    }

    // The leaving tenant's share of the room's electricity and water
    public class MoveOutUtilities
    {
        // MonthReading: this month was already read, so its reading is used.
        // Readings: the caretaker reads the meters on move-out day.
        // Manual: the room has no earlier reading, so the amounts are typed.
        public string Mode { get; set; } = "Readings";
        public int? RoomId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public bool ElectricIncluded { get; set; }
        public bool WaterIncluded { get; set; }
        public decimal? PreviousElectric { get; set; }
        public decimal? PreviousWater { get; set; }
        public DateTime? PreviousReadingDate { get; set; }
        public decimal ElectricRate { get; set; }
        public decimal WaterRate { get; set; }

        // Results
        public decimal Electric { get; set; }
        public decimal Water { get; set; }
        public decimal ElectricUsage { get; set; }
        public decimal WaterUsage { get; set; }
        public List<string> Lines { get; set; } = new();
        public string? Error { get; set; }
    }

    // One line of the tenant's statement of account
    public class LedgerEntry
    {
        public DateTime Date { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public decimal Charge { get; set; }
        public decimal Payment { get; set; }
        public decimal RunningBalance { get; set; }
    }
}
