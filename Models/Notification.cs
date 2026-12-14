using System.ComponentModel.DataAnnotations;

namespace BoardMate.Models
{
    // A personal alert sent to one user account (tenant or guardian)
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Link { get; set; }

        public DateTime DateSent { get; set; }
        public bool IsRead { get; set; }
    }
}
