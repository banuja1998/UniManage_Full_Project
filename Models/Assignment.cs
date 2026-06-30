using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniManage.Models
{
    public class Assignment
    {
        [Key]
        public int AssignmentId { get; set; }

        public int CourseId { get; set; }
        public int LecturerId { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        public DateTime DueDate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalPoints { get; set; } = 100;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Course? Course { get; set; }
        public User? Lecturer { get; set; }
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }
}