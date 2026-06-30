using System;
using System.ComponentModel.DataAnnotations;

namespace UniManage.ViewModels
{
    public class CreateAssignmentViewModel
    {
        public int CourseId { get; set; }

        [Required(ErrorMessage = "Assignment title is required.")]
        [StringLength(150)]
        public string Title { get; set; }

        [StringLength(1000)]
        public string Description { get; set; }

        [Required(ErrorMessage = "Due date is required.")]
        public DateTime DueDate { get; set; }

        [Range(1, 1000, ErrorMessage = "Total points must be between 1 and 1000.")]
        public int TotalPoints { get; set; } = 100;
    }
}