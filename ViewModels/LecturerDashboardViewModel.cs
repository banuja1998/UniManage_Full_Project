namespace UniManage.ViewModels
{
    public class LecturerDashboardViewModel
    {
        public string LecturerName { get; set; } = "";
        public int TeachingCoursesCount { get; set; }
        public int TotalStudentsCount { get; set; }
        public int PendingReviewsCount { get; set; }
        public decimal AverageGrade { get; set; }

        public List<LecturerCourseCardViewModel> MyCourses { get; set; } = new();
        public List<RecentSubmissionViewModel> RecentSubmissions { get; set; } = new();
    }

    public class LecturerCourseCardViewModel
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public string Description { get; set; } = "";
        public int EnrolledStudents { get; set; }
        public int PendingSubmissions { get; set; }
        public decimal AverageGrade { get; set; }
    }

    public class RecentSubmissionViewModel
    {
        public int SubmissionId { get; set; }
        public string StudentName { get; set; } = "";
        public string AssignmentTitle { get; set; } = "";
        public DateTime SubmittedAt { get; set; }
        public decimal? Grade { get; set; }
        public bool IsPending => !Grade.HasValue;
    }
}