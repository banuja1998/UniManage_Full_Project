using System.ComponentModel.DataAnnotations;

namespace UniManage.ViewModels
{
    public class LecturerManageCourseViewModel
    {
        public int CourseId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Course Code")]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Course Name")]
        public string? CourseName { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(0, 10)]
        public int Credits { get; set; }

        [Range(1, 1000)]
        public int Capacity { get; set; }

        [Display(Name = "Schedule")]
        public string? ScheduleText { get; set; }

        public List<StudentCourseItemViewModel> Students { get; set; } = new();
        public List<AssignmentItemViewModel> Assignments { get; set; } = new();
        public AssignmentFormViewModel NewAssignment { get; set; } = new();
    }

    public class StudentCourseItemViewModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RegistrationNumber { get; set; } = string.Empty;
    }

    public class AssignmentItemViewModel
    {
        public int AssignmentId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime DueDate { get; set; }
        public decimal TotalPoints { get; set; }
        public int SubmissionCount { get; set; }
    }

    public class AssignmentFormViewModel
    {
        public int AssignmentId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; } = DateTime.Now.AddDays(7);

        [Range(typeof(decimal), "1", "1000")]
        [Display(Name = "Total Points")]
        public decimal TotalPoints { get; set; } = 100;
    }
}