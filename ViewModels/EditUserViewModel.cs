using System.ComponentModel.DataAnnotations;
using UniManage.Models;

namespace UniManage.ViewModels
{
    public class EditUserViewModel
    {
        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; }

        [StringLength(255, MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string? Password { get; set; }

        [Required]
        public UserRole Role { get; set; }

        [StringLength(30)]
        [Display(Name = "Registration Number")]
        public string? RegistrationNumber { get; set; }

        public bool IsActive { get; set; }
    }
}