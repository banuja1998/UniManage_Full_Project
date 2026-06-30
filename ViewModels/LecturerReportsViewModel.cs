namespace UniManage.ViewModels
{
    public class LecturerReportsViewModel
    {
        public int TotalCourses { get; set; }
        public int TotalStudents { get; set; }
        public int TotalAssignments { get; set; }
        public int TotalSubmissions { get; set; }
        public int GradedSubmissions { get; set; }
        public int PendingSubmissions { get; set; }
        public decimal AverageGrade { get; set; }

        public List<LecturerCourseReportItemViewModel> CourseReports { get; set; } = new();
    }

    public class LecturerCourseReportItemViewModel
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int StudentCount { get; set; }
        public int AssignmentCount { get; set; }
    }
}