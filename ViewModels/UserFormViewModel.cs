using System.ComponentModel.DataAnnotations;
using BoardMate.Models;

namespace BoardMate.ViewModels
{
    public class UserFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(30, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        // Required when creating. When editing, leave it blank to keep the current password.
        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [Required]
        public string Role { get; set; } = Roles.Tenant;

        [RegularExpression(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", ErrorMessage = "Please enter a valid email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(12, ErrorMessage = "Contact number must not exceed 12 digits.")]
        [RegularExpression(@"^\d{1,12}$", ErrorMessage = "Contact number must contain digits only and not exceed 12 digits.")]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }

        [Display(Name = "Active (can log in)")]
        public bool IsActive { get; set; } = true;
    }
}
