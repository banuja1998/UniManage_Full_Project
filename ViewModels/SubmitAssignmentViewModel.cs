using System;
using System.ComponentModel.DataAnnotations;

namespace UniManage.ViewModels
{
    public class SubmitAssignmentViewModel
    {
        public int AssignmentId { get; set; }

        public string AssignmentTitle { get; set; } = "";
        public string CourseName { get; set; } = "";
        public string CourseCode { get; set; } = "";
        public string Description { get; set; } = "";

        public DateTime DueDate { get; set; }

        public string? ExistingFilePath { get; set; }

        [StringLength(1000)]
        public string? Comments { get; set; }
    }
}