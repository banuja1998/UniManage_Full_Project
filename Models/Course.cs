using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Course
    {
        [Key]
        public int CourseId { get; set; }

        [Required]
        [StringLength(20)]
        public string CourseCode { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; }

        [StringLength(150)]
        public string? CourseName { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        public int Credits { get; set; }

        public int Capacity { get; set; }

        public int? EnrolledCount { get; set; }

        public int? PrerequisiteCourseId { get; set; }

        public int? LecturerId { get; set; }
        public User? Lecturer { get; set; }

        [StringLength(100)]
        public string? ScheduleText { get; set; }

        [StringLength(100)]
        public string? Room { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
        public ICollection<CourseMaterial> Materials { get; set; } = new List<CourseMaterial>();
    }
}