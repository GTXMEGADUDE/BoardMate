using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class Bill
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }

        [Display(Name = "Room Rent")]
        public decimal RentAmount { get; set; }

        [Display(Name = "Electricity Share")]
        public decimal ElectricShare { get; set; }

        [Display(Name = "Water Share")]
        public decimal WaterShare { get; set; }

        [Display(Name = "Appliance Fee")]
        public decimal ApplianceFee { get; set; }

        [Display(Name = "Other Charges")]
        public decimal OtherCharges { get; set; }

        [StringLength(200)]
        [Display(Name = "Other Charges Description")]
        public string? OtherChargesDescription { get; set; }

        [Display(Name = "Late Fee")]
        public decimal LateFee { get; set; }

        [Display(Name = "Previous Balance")]
        public decimal PreviousBalance { get; set; }

        [Display(Name = "Amount Paid")]
        public decimal AmountPaid { get; set; }

        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; }

        [Display(Name = "Date Generated")]
        public DateTime DateGenerated { get; set; }

        public int DaysStayed { get; set; }
        public int DaysInMonth { get; set; }

        // The tenant's share of the room's consumption (for usage awareness)
        public decimal ElectricUsage { get; set; }
        public decimal WaterUsage { get; set; }

        // Step-by-step computation shown to the tenant
        public string? Breakdown { get; set; }

        public bool IsFinalBill { get; set; }

        // Final bills only: the room whose meters were read on move-out day.
        // The utilities charged here are taken out before the room's monthly cost is shared.
        public int? MoveOutRoomId { get; set; }

        // When true, the balance of this bill was moved to the next bill
        public bool IsCarriedOver { get; set; }

        public DateTime? LastReminderSent { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // ---------- Not saved in the database: computed from the amounts above

        public string BillNumber => $"B{Year}{Month:00}-{Id:0000}";

        public string PeriodName =>
            Year >= 1 && Month >= 1 && Month <= 12 ? new DateTime(Year, Month, 1).ToString("MMMM yyyy") : string.Empty;

        public decimal CurrentCharges =>
            RentAmount + ElectricShare + WaterShare + ApplianceFee + OtherCharges + LateFee;

        public decimal TotalAmount => CurrentCharges + PreviousBalance;

        public decimal Balance => TotalAmount - AmountPaid;

        public string Status
        {
            get
            {
                if (IsCarriedOver) return "Carried Over";
                if (Balance <= 0) return "Paid";
                if (OverdueAmount > 0) return "Overdue";
                if (AmountPaid > 0) return "Partial";
                return "Unpaid";
            }
        }

        // The part of the balance that is already past due.
        // A balance carried over from an earlier bill is past due right away.
        public decimal OverdueAmount
        {
            get
            {
                if (IsCarriedOver || Balance <= 0) return 0;
                if (DateTime.Today > DueDate) return Balance;
                return Math.Max(0, PreviousBalance - AmountPaid);
            }
        }

        public int DaysOverdue
        {
            get
            {
                if (OverdueAmount <= 0) return 0;
                if (DateTime.Today > DueDate) return (DateTime.Today - DueDate).Days;
                // only the carried-over part is late: count from the end of the bill's month
                if (Year < 1 || Month < 1 || Month > 12) return 0;
                return Math.Max(1, (DateTime.Today - new DateTime(Year, Month, 1).AddMonths(1)).Days);
            }
        }
    }
}
