using System.ComponentModel.DataAnnotations;

namespace UniManage.ViewModels
{
    public class SystemSettingsViewModel
    {
        [Required]
        [Display(Name = "Current Semester")]
        public string SemesterName { get; set; }

        [Display(Name = "Max Enrollment Per Course")]
        public int MaxEnrollmentPerCourse { get; set; }

        [Display(Name = "Enable Notifications")]
        public bool EnableNotifications { get; set; }

        [Display(Name = "Enable Two Factor Authentication")]
        public bool EnableTwoFactorAuth { get; set; }
    }
}