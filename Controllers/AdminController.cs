using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using UniManage.Data;
using UniManage.Models;
using UniManage.ViewModels;

namespace UniManage.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Dashboard()
        {
            return View();
        }

        // =========================
        // COURSE MANAGEMENT
        // =========================

        [HttpGet]
        public async Task<IActionResult> CourseManagement()
        {
            var courses = await _context.Courses
                .Include(c => c.Lecturer)
                .ToListAsync();

            return View(courses);
        }

        [HttpGet]
        public IActionResult CreateCourse()
        {
            ViewBag.Lecturers = _context.Users
                .Where(u => u.Role == UserRole.Lecturer && u.IsActive)
                .ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(Course model)
        {
            ViewBag.Lecturers = await _context.Users
                .Where(u => u.Role == UserRole.Lecturer && u.IsActive)
                .ToListAsync();

            model.Title = string.IsNullOrWhiteSpace(model.Title) ? model.CourseName ?? "" : model.Title;
            model.CourseName = string.IsNullOrWhiteSpace(model.CourseName) ? model.Title : model.CourseName;
            model.Description ??= "";
            model.ScheduleText ??= "";
            model.Room ??= "";
            model.CreatedAt = DateTime.Now;
            model.UpdatedAt = null;
            model.IsActive = true;
            model.EnrolledCount = 0;

            if (!ModelState.IsValid)
                return View(model);

            _context.Courses.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Course created successfully.";
            return RedirectToAction(nameof(CourseManagement));
        }

        [HttpGet]
        public async Task<IActionResult> EditCourse(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null)
            {
                return NotFound();
            }

            ViewBag.Lecturers = _context.Users
                .Where(u => u.Role == UserRole.Lecturer && u.IsActive)
                .ToList();

            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(Course model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Lecturers = _context.Users
                    .Where(u => u.Role == UserRole.Lecturer && u.IsActive)
                    .ToList();

                return View(model);
            }

            var existingCourse = await _context.Courses.FindAsync(model.CourseId);
            if (existingCourse == null)
            {
                return NotFound();
            }

            existingCourse.CourseCode = model.CourseCode;
        
            existingCourse.CourseName = model.Title;
            existingCourse.Description = model.Description;
            existingCourse.Credits = model.Credits;
            existingCourse.Capacity = model.Capacity;
            existingCourse.LecturerId = model.LecturerId;
            existingCourse.ScheduleText = model.ScheduleText;
            existingCourse.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Course updated successfully.";
            return RedirectToAction(nameof(CourseManagement));
        }

        [HttpGet]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.CourseId == id);
            if (course == null)
            {
                return NotFound();
            }

            var enrollments = await _context.Enrollments
                .Where(e => e.CourseId == id)
                .ToListAsync();

            var assignments = await _context.Assignments
                .Where(a => a.CourseId == id)
                .ToListAsync();

            var materials = await _context.CourseMaterials
                .Where(m => m.CourseId == id)
                .ToListAsync();

            var assignmentIds = assignments.Select(a => a.AssignmentId).ToList();

            var submissions = await _context.Submissions
                .Where(s => assignmentIds.Contains(s.AssignmentId))
                .ToListAsync();

            if (submissions.Any())
                _context.Submissions.RemoveRange(submissions);

            if (materials.Any())
                _context.CourseMaterials.RemoveRange(materials);

            if (enrollments.Any())
                _context.Enrollments.RemoveRange(enrollments);

            if (assignments.Any())
                _context.Assignments.RemoveRange(assignments);

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Course deleted successfully.";
            return RedirectToAction(nameof(CourseManagement));
        }

        // =========================
        // USER MANAGEMENT
        // =========================

        [HttpGet]
        public async Task<IActionResult> UserManagement()
        {
            var users = await _context.Users
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public IActionResult CreateUser()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == model.Email);

            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email already exists.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                PasswordHash = HashPassword(model.Password),
                Role = model.Role,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "User created successfully.";
            return RedirectToAction(nameof(UserManagement));
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var model = new EditUserViewModel
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                RegistrationNumber = user.RegistrationNumber,
                Password = string.Empty,
                Role = user.Role,
                IsActive = user.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FindAsync(model.UserId);
            if (user == null)
            {
                return NotFound();
            }

            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == model.Email && u.UserId != model.UserId);

            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email already exists.");
                return View(model);
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.RegistrationNumber = model.RegistrationNumber;
            user.Role = model.Role;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                user.PasswordHash = HashPassword(model.Password);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "User updated successfully.";
            return RedirectToAction(nameof(UserManagement));
        }

        [HttpGet]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        [HttpPost, ActionName("DeleteUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUserConfirmed(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
            if (user == null)
            {
                return NotFound();
            }

            user.IsActive = false;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "User deactivated successfully.";
            return RedirectToAction(nameof(UserManagement));
        }

        // =========================
        // REPORTS
        // =========================

        [HttpGet]
        public IActionResult Reports()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetReportsData()
        {
            var totalStudents = await _context.Users
                .CountAsync(u => u.Role == UserRole.Student && u.IsActive);

            var totalLecturers = await _context.Users
                .CountAsync(u => u.Role == UserRole.Lecturer && u.IsActive);

            var totalCourses = await _context.Courses.CountAsync();
            var totalEnrollments = await _context.Enrollments.CountAsync();
            var totalAssignments = await _context.Assignments.CountAsync();
            var totalSubmissions = await _context.Submissions.CountAsync();

            var coursePopularity = await _context.Courses
                .Select(c => new
                {
                    course = c.Title,
                    enrolledStudents = _context.Enrollments.Count(e => e.CourseId == c.CourseId)
                })
                .OrderByDescending(x => x.enrolledStudents)
                .Take(10)
                .ToListAsync();

            var studentPerformance = await _context.Users
                .Where(u => u.Role == UserRole.Student && u.IsActive)
                .Select(u => new
                {
                    student = u.FullName,
                    averageGrade = _context.Submissions
                        .Where(s => s.StudentId == u.UserId && s.Grade.HasValue)
                        .Average(s => (decimal?)s.Grade) ?? 0
                })
                .OrderByDescending(x => x.averageGrade)
                .Take(10)
                .ToListAsync();

            var workloadAnalysis = await _context.Courses
                .Select(c => new
                {
                    course = c.Title,
                    assignments = _context.Assignments.Count(a => a.CourseId == c.CourseId),
                    submissions = _context.Assignments
                        .Where(a => a.CourseId == c.CourseId)
                        .Join(_context.Submissions,
                            a => a.AssignmentId,
                            s => s.AssignmentId,
                            (a, s) => s)
                        .Count()
                })
                .Take(10)
                .ToListAsync();

            return Json(new
            {
                summary = new
                {
                    totalStudents,
                    totalLecturers,
                    totalCourses,
                    totalEnrollments,
                    totalAssignments,
                    totalSubmissions
                },
                coursePopularity,
                studentPerformance,
                workloadAnalysis
            });
        }



        // =========================
        // OTHER PAGES
        // =========================

        // GET
        public async Task<IActionResult> Settings()
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();

            if (settings == null)
            {
                return View(new SystemSettingsViewModel());
            }

            var vm = new SystemSettingsViewModel
            {
                SemesterName = settings.SemesterName,
                MaxEnrollmentPerCourse = settings.MaxEnrollmentPerCourse,
                EnableNotifications = settings.EnableNotifications,
                EnableTwoFactorAuth = settings.EnableTwoFactorAuth
            };

            return View(vm);
        }

        // POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings(SystemSettingsViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var settings = await _context.SystemSettings.FirstOrDefaultAsync();

            if (settings == null)
            {
                settings = new SystemSetting();
                _context.SystemSettings.Add(settings);
            }

            settings.SemesterName = model.SemesterName;
            settings.MaxEnrollmentPerCourse = model.MaxEnrollmentPerCourse;
            settings.EnableNotifications = model.EnableNotifications;
            settings.EnableTwoFactorAuth = model.EnableTwoFactorAuth;
            settings.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Settings updated successfully!";

            return RedirectToAction(nameof(Settings));
        }


        // =========================
        // PASSWORD HASH
        // =========================

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}