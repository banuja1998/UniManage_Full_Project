using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Enrollment
    {
        [Key]
        public int EnrollmentId { get; set; }
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public DateTime EnrolledAt { get; set; } = DateTime.Now;
        public decimal? FinalGrade { get; set; }

        public User Student { get; set; }
        public Course Course { get; set; }
    }
}
