using System;
using System.Collections.Generic;

namespace UniManage.ViewModels
{
    public class StudentAssignmentsViewModel
    {
        public string ActiveTab { get; set; } = "all";
        public List<StudentAssignmentItemViewModel> Assignments { get; set; } = new();
    }

    public class StudentAssignmentItemViewModel
    {
        public int AssignmentId { get; set; }
        public string Title { get; set; } = "";
        public string CourseName { get; set; } = "";
        public string CourseCode { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime DueDate { get; set; }
        public int Points { get; set; }

        public bool IsSubmitted { get; set; }
        public decimal? Grade { get; set; }
        public string? Feedback { get; set; }
    }
}