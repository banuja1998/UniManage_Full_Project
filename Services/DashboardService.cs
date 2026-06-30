using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;
using UniManage.Models.Dashboard;

namespace UniManage.Services
{
    public class DashboardService
    {
        private readonly ApplicationDbContext _context;

        public DashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> CountStudentCoursesAsync(int studentId)
            => await _context.Enrollments.CountAsync(x => x.StudentId == studentId);

        public async Task<int> CountPendingAssignmentsAsync(int studentId)
            => await _context.Assignments.CountAsync(a =>
                _context.Enrollments.Any(e => e.StudentId == studentId && e.CourseId == a.CourseId) &&
                !_context.Submissions.Any(s => s.StudentId == studentId && s.AssignmentId == a.AssignmentId));

        public async Task<int> CountUnreadMessagesAsync(int userId)
            => await _context.Messages.CountAsync(x => x.ReceiverId == userId && !x.IsRead);

        public async Task<int> CountTeachingCoursesAsync(int lecturerId)
            => await _context.Courses.CountAsync(x => x.LecturerId == lecturerId);

        public async Task<int> CountTotalStudentsForLecturerAsync(int lecturerId)
            => await _context.Enrollments.CountAsync(x => x.Course.LecturerId == lecturerId);

        public async Task<int> CountPendingReviewsAsync(int lecturerId)
            => await _context.Submissions.CountAsync(x => x.Assignment.Course.LecturerId == lecturerId && x.Grade == null);

        public async Task<int> TotalStudentsAsync()
            => await _context.Users.CountAsync(x => x.Role == UserRole.Student);

        public async Task<int> ActiveCoursesAsync()
            => await _context.Courses.CountAsync(x => x.IsActive);

        public async Task<int> ActiveLecturersAsync()
            => await _context.Users.CountAsync(x => x.Role == UserRole.Lecturer && x.IsActive);

        public async Task<double> AverageEnrollmentAsync()
        {
            var activeCourses = await _context.Courses
                .Where(c => c.IsActive)
                .Select(c => new
                {
                    c.CourseId,
                    EnrollmentCount = _context.Enrollments.Count(e => e.CourseId == c.CourseId)
                })
                .ToListAsync();

            if (!activeCourses.Any())
                return 0;

            return Math.Round(activeCourses.Average(x => x.EnrollmentCount), 1);
        }

        public async Task<List<string>> GetEnrollmentMonthsAsync()
        {
            return new List<string> { "Oct", "Nov", "Dec", "Jan", "Feb", "Mar" };
        }

        public async Task<List<int>> GetEnrollmentTrendAsync()
        {
            // Replace with real monthly enrollment logic if needed
            return new List<int> { 1100, 1150, 1180, 1200, 1240, 1260 };
        }

        public async Task<List<string>> GetPopularCourseLabelsAsync()
        {
            var labels = await _context.Courses
                .OrderByDescending(c => _context.Enrollments.Count(e => e.CourseId == c.CourseId))
                .Take(5)
                .Select(c => c.CourseCode)
                .ToListAsync();

            return labels;
        }

        public async Task<List<int>> GetPopularCourseValuesAsync()
        {
            var values = await _context.Courses
                .OrderByDescending(c => _context.Enrollments.Count(e => e.CourseId == c.CourseId))
                .Take(5)
                .Select(c => _context.Enrollments.Count(e => e.CourseId == c.CourseId))
                .ToListAsync();

            return values;
        }

        public async Task<double> GetStudentGrowthPercentAsync()
        {
            // Example fixed value, later you can calculate monthly growth
            return 8.3;
        }

        public async Task<double> GetCourseCompletionPercentAsync()
        {
            var totalAssignments = await _context.Assignments.CountAsync();

            if (totalAssignments == 0)
                return 0;

            var completedSubmissions = await _context.Submissions.CountAsync(s => s.Grade != null);

            var percentage = ((double)completedSubmissions / totalAssignments) * 100;
            return Math.Round(percentage, 1);
        }

        public async Task<double> GetSystemUsagePercentAsync()
        {
            // Example fixed value
            return 95.0;
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            return new AdminDashboardDto
            {
                TotalStudents = await TotalStudentsAsync(),
                ActiveCourses = await ActiveCoursesAsync(),
                ActiveLecturers = await ActiveLecturersAsync(),
                AverageEnrollment = await AverageEnrollmentAsync(),
                EnrollmentMonths = await GetEnrollmentMonthsAsync(),
                EnrollmentTrend = await GetEnrollmentTrendAsync(),
                PopularCourseLabels = await GetPopularCourseLabelsAsync(),
                PopularCourseValues = await GetPopularCourseValuesAsync(),
                StudentGrowthPercent = await GetStudentGrowthPercentAsync(),
                CourseCompletionPercent = await GetCourseCompletionPercentAsync(),
                SystemUsagePercent = await GetSystemUsagePercentAsync()
            };
        }
    }
}