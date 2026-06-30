using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Submission
    {
        [Key]
        public int SubmissionId { get; set; }
        public int AssignmentId { get; set; }
        public int StudentId { get; set; }

        [StringLength(255)]
        public string FilePath { get; set; }

        [StringLength(1000)]
        public string Comments { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.Now;
        public decimal? Grade { get; set; }

        [StringLength(1000)]
        public string Feedback { get; set; }

        public DateTime? GradedAt { get; set; }

        public Assignment Assignment { get; set; }
        public User Student { get; set; }
    }
}
