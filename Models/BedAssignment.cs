using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    // One stay of a tenant in a bed.
    // StartDate is counted, EndDate (the day the tenant left) is not counted.
    public class BedAssignment
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public int BedId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        [StringLength(300)]
        public string Remarks { get; set; } = string.Empty;
    }
}
