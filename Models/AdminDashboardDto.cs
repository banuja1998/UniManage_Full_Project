namespace UniManage.Models.Dashboard
{
    public class AdminDashboardDto
    {
        public int TotalStudents { get; set; }
        public int ActiveCourses { get; set; }
        public int ActiveLecturers { get; set; }
        public double AverageEnrollment { get; set; }

        public List<string> EnrollmentMonths { get; set; } = new();
        public List<int> EnrollmentTrend { get; set; } = new();

        public List<string> PopularCourseLabels { get; set; } = new();
        public List<int> PopularCourseValues { get; set; } = new();

        public double StudentGrowthPercent { get; set; }
        public double CourseCompletionPercent { get; set; }
        public double SystemUsagePercent { get; set; }
    }
}