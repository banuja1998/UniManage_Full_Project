using System;
using System.Collections.Generic;

namespace UniManage.ViewModels
{
    public class StudentDashboardViewModel
    {
        public int EnrolledCourses { get; set; }
        public decimal CurrentGPA { get; set; }
        public int PendingAssignments { get; set; }
        public int UnreadMessages { get; set; }

        public List<StudentDashboardCourseViewModel> MyCourses { get; set; } = new();
        public List<StudentDashboardAssignmentViewModel> UpcomingAssignments { get; set; } = new();
        public List<StudentDashboardGradeViewModel> RecentGrades { get; set; } = new();
    }

    public class StudentDashboardCourseViewModel
    {
        public string CourseCode { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public string Grade { get; set; } = "";
        public int Progress { get; set; }
    }

    public class StudentDashboardAssignmentViewModel
    {
        public string Title { get; set; } = "";
        public string CourseCode { get; set; } = "";
        public DateTime DueDate { get; set; }
        public bool IsSubmitted { get; set; }
    }

    public class StudentDashboardGradeViewModel
    {
        public string AssignmentTitle { get; set; } = "";
        public string CourseCode { get; set; } = "";
        public string Score { get; set; } = "";
        public string Feedback { get; set; } = "";
    }
}