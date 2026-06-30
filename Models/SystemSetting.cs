using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class SystemSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string SemesterName { get; set; }

        public int MaxEnrollmentPerCourse { get; set; }

        public bool EnableNotifications { get; set; }

        public bool EnableTwoFactorAuth { get; set; }

        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }
}