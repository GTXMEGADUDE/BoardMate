using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    public class Notice
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Category { get; set; } = "Announcement";

        [Display(Name = "Date Posted")]
        public DateTime DatePosted { get; set; }

        // The account that posted the notice
        [Display(Name = "Posted By")]
        public int? PostedByUserId { get; set; }

        public bool IsPinned { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public static readonly string[] Categories =
            { "Announcement", "House Rules", "Curfew", "Payment Reminder", "Maintenance" };
    }
}
