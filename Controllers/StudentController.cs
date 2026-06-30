using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using UniManage.Attributes;
using UniManage.Data;
using UniManage.Models;
using UniManage.Services;
using UniManage.ViewModels;

namespace UniManage.Controllers
{
    [RoleAuthorize("Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly DashboardService _dashboardService;

        public StudentController(ApplicationDbContext context, DashboardService dashboardService)
        {
            _context = context;
            _dashboardService = dashboardService;
        }

        private int CurrentUserId
        {
            get
            {
                var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return string.IsNullOrEmpty(claim) ? 0 : int.Parse(claim);
            }
        }

        public async Task<IActionResult> Dashboard()
        {
            var studentId = CurrentUserId;

            if (studentId == 0)
            {
                return RedirectToAction("Login", "Account");
            }

            var enrolledCourses = await _dashboardService.CountStudentCoursesAsync(studentId);
            var pendingAssignments = await _dashboardService.CountPendingAssignmentsAsync(studentId);
            var unreadMessages = await _dashboardService.CountUnreadMessagesAsync(studentId);

            var enrollments = await _context.Enrollments
                .Where(e => e.StudentId == studentId)
                .Include(e => e.Course)
                .ToListAsync();

            var myCourses = enrollments.Select(e => new StudentDashboardCourseViewModel
            {
                CourseCode = e.Course?.CourseCode ?? "",
                CourseTitle = e.Course?.Title ?? e.Course?.CourseName ?? "",
                Grade = e.FinalGrade.HasValue ? ConvertGrade(e.FinalGrade.Value) : "-",
                Progress = e.FinalGrade.HasValue ? 100 : 75
            }).ToList();

            var upcomingAssignments = await _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions)
                .Where(a => a.Course.Enrollments.Any(x => x.StudentId == studentId))
                .OrderBy(a => a.DueDate)
                .Take(5)
                .Select(a => new StudentDashboardAssignmentViewModel
                {
                    Title = a.Title,
                    CourseCode = a.Course.CourseCode,
                    DueDate = a.DueDate,
                    IsSubmitted = a.Submissions.Any(s => s.StudentId == studentId)
                })
                .ToListAsync();

            var recentGrades = await _context.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Course)
                .Where(s => s.StudentId == studentId && s.Grade.HasValue)
                .OrderByDescending(s => s.GradedAt ?? s.SubmittedAt)
                .Take(5)
                .Select(s => new StudentDashboardGradeViewModel
                {
                    AssignmentTitle = s.Assignment.Title,
                    CourseCode = s.Assignment.Course.CourseCode,
                    Score = s.Grade.HasValue
                        ? s.Grade.Value.ToString("0") + "/" + (s.Assignment.TotalPoints > 0 ? s.Assignment.TotalPoints.ToString() : "100")
                        : "-",
                    Feedback = s.Feedback ?? "-"
                })
                .ToListAsync();

            decimal currentGpa = 0;
            var gradedEnrollments = enrollments.Where(e => e.FinalGrade.HasValue).ToList();

            if (gradedEnrollments.Any())
            {
                currentGpa = gradedEnrollments.Average(e => ConvertToGpa(e.FinalGrade!.Value));
            }

            var vm = new StudentDashboardViewModel
            {
                EnrolledCourses = enrolledCourses,
                CurrentGPA = Math.Round(currentGpa, 2),
                PendingAssignments = pendingAssignments,
                UnreadMessages = unreadMessages,
                MyCourses = myCourses,
                UpcomingAssignments = upcomingAssignments,
                RecentGrades = recentGrades
            };

            return View(vm);
        }

        private string ConvertGrade(decimal marks)
        {
            if (marks >= 85) return "A";
            if (marks >= 75) return "B+";
            if (marks >= 70) return "B";
            if (marks >= 65) return "B-";
            if (marks >= 60) return "C+";
            if (marks >= 55) return "C";
            if (marks >= 50) return "C-";
            if (marks >= 45) return "D";
            return "F";
        }

        private decimal ConvertToGpa(decimal marks)
        {
            if (marks >= 85) return 4.0m;
            if (marks >= 75) return 3.7m;
            if (marks >= 70) return 3.3m;
            if (marks >= 65) return 3.0m;
            if (marks >= 60) return 2.7m;
            if (marks >= 55) return 2.3m;
            if (marks >= 50) return 2.0m;
            if (marks >= 45) return 1.0m;
            return 0.0m;
        }

        public async Task<IActionResult> MyCourses()
        {
            var enrollments = await _context.Enrollments
                .Where(x => x.StudentId == CurrentUserId)
                .Include(x => x.Course)
                    .ThenInclude(c => c.Lecturer)
                .ToListAsync();

            return View(enrollments);
        }

        public async Task<IActionResult> BrowseCourses(string search)
        {
            var query = _context.Courses
                .Include(x => x.Lecturer)
                .Where(x => x.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x => x.CourseCode.Contains(search) || x.Title.Contains(search));
            }

            return View(await query.ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int id)
        {
            var course = await _context.Courses
                .Include(x => x.Enrollments)
                .FirstOrDefaultAsync(x => x.CourseId == id);

            if (course == null)
                return NotFound();

            var alreadyEnrolled = await _context.Enrollments
                .AnyAsync(x => x.StudentId == CurrentUserId && x.CourseId == id);

            if (!alreadyEnrolled && course.Enrollments.Count < course.Capacity)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    CourseId = id,
                    StudentId = CurrentUserId
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(MyCourses));
        }

        public async Task<IActionResult> Assignments(string tab = "all")
        {
            var studentIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(studentIdClaim) || !int.TryParse(studentIdClaim, out int studentId))
            {
                return RedirectToAction("Login", "Account");
            }

            var assignments = await _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions)
                .Where(a => a.Course.Enrollments.Any(e => e.StudentId == studentId))
                .OrderBy(a => a.DueDate)
                .Select(a => new StudentAssignmentItemViewModel
                {
                    AssignmentId = a.AssignmentId,
                    Title = a.Title,
                    CourseName = a.Course.Title ?? a.Course.CourseName ?? "",
                    CourseCode = a.Course.CourseCode ?? "",
                    Description = a.Description ?? "",
                    DueDate = a.DueDate,
                    Points = (int)(a.TotalPoints > 0 ? a.TotalPoints : 100),
                    IsSubmitted = a.Submissions.Any(s => s.StudentId == studentId),
                    Grade = a.Submissions
                        .Where(s => s.StudentId == studentId)
                        .Select(s => s.Grade)
                        .FirstOrDefault(),
                    Feedback = a.Submissions
                        .Where(s => s.StudentId == studentId)
                        .Select(s => s.Feedback)
                        .FirstOrDefault()
                })
                .ToListAsync();

            assignments = tab?.ToLower() switch
            {
                "pending" => assignments.Where(a => !a.IsSubmitted).ToList(),
                "submitted" => assignments.Where(a => a.IsSubmitted).ToList(),
                _ => assignments
            };

            var vm = new StudentAssignmentsViewModel
            {
                ActiveTab = (tab ?? "all").ToLower(),
                Assignments = assignments
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> SubmitAssignment(int id)
        {
            var studentIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(studentIdClaim) || !int.TryParse(studentIdClaim, out int studentId))
            {
                return RedirectToAction("Login", "Account");
            }

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);

            if (assignment == null)
            {
                return NotFound();
            }

            var existingSubmission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == studentId);

            var vm = new SubmitAssignmentViewModel
            {
                AssignmentId = assignment.AssignmentId,
                AssignmentTitle = assignment.Title ?? "",
                CourseName = assignment.Course?.Title ?? assignment.Course?.CourseName ?? "",
                CourseCode = assignment.Course?.CourseCode ?? "",
                Description = assignment.Description ?? "",
                DueDate = assignment.DueDate,
                ExistingFilePath = existingSubmission?.FilePath,
                Comments = existingSubmission?.Comments
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAssignment(SubmitAssignmentViewModel model, IFormFile? submissionFile)
        {
            var studentIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(studentIdClaim) || !int.TryParse(studentIdClaim, out int studentId))
            {
                return RedirectToAction("Login", "Account");
            }

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == model.AssignmentId);

            if (assignment == null)
            {
                return NotFound();
            }

            model.AssignmentTitle = assignment.Title ?? "";
            model.CourseName = assignment.Course?.Title ?? assignment.Course?.CourseName ?? "";
            model.CourseCode = assignment.Course?.CourseCode ?? "";
            model.Description = assignment.Description ?? "";
            model.DueDate = assignment.DueDate;

            if (submissionFile == null || submissionFile.Length == 0)
            {
                ModelState.AddModelError("", "Please choose a file to upload.");
                return View(model);
            }

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "submissions");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var extension = Path.GetExtension(submissionFile.FileName);
            var fileName = $"{Guid.NewGuid()}{extension}";
            var fullFilePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(fullFilePath, FileMode.Create))
            {
                await submissionFile.CopyToAsync(stream);
            }

            var dbFilePath = "/uploads/submissions/" + fileName;

            var existingSubmission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.AssignmentId == model.AssignmentId && s.StudentId == studentId);

            if (existingSubmission == null)
            {
                var submission = new Submission
                {
                    AssignmentId = model.AssignmentId,
                    StudentId = studentId,
                    FilePath = dbFilePath,
                    Comments = model.Comments,
                    SubmittedAt = DateTime.Now
                };

                _context.Submissions.Add(submission);
            }
            else
            {
                existingSubmission.FilePath = dbFilePath;
                existingSubmission.Comments = model.Comments;
                existingSubmission.SubmittedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment submitted successfully.";
            return RedirectToAction("Assignments");
        }

        private async Task<List<SelectListItem>> GetRecipientsAsync(int studentId)
        {
            var users = await _context.Users
                .Where(u => u.UserId != studentId && u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            return users.Select(u => new SelectListItem
            {
                Value = u.UserId.ToString(),
                Text = $"{u.FullName} ({u.Role})"
            }).ToList();
        }

        public async Task<IActionResult> Messages(int? id, string? search, bool compose = false)
        {
            var studentId = CurrentUserId;

            if (studentId == 0)
            {
                return RedirectToAction("Login", "Account");
            }

            var student = await _context.Users.FirstOrDefaultAsync(u => u.UserId == studentId);

            var query = _context.Messages
                .Include(m => m.Sender)
                .Where(m => m.ReceiverId == studentId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(m =>
                    m.Subject.Contains(search) ||
                    m.Body.Contains(search) ||
                    m.Sender.FullName.Contains(search));
            }

            var messages = await query
                .OrderByDescending(m => m.SentAt)
                .Select(m => new StudentMessageItemViewModel
                {
                    MessageId = m.MessageId,
                    SenderName = m.Sender != null ? m.Sender.FullName : "Unknown Sender",
                    Subject = m.Subject,
                    Body = m.Body,
                    SentAt = m.SentAt,
                    IsRead = m.IsRead
                })
                .ToListAsync();

            StudentMessageItemViewModel? selectedMessage = null;

            if (id.HasValue)
            {
                selectedMessage = messages.FirstOrDefault(m => m.MessageId == id.Value);

                var dbMessage = await _context.Messages
                    .FirstOrDefaultAsync(m => m.MessageId == id.Value && m.ReceiverId == studentId);

                if (dbMessage != null && !dbMessage.IsRead)
                {
                    dbMessage.IsRead = true;
                    await _context.SaveChangesAsync();

                    if (selectedMessage != null)
                    {
                        selectedMessage.IsRead = true;
                    }
                }
            }

            var vm = new StudentMessagesViewModel
            {
                StudentName = student?.FullName ?? User.Identity?.Name ?? "Student",
                Messages = messages,
                SelectedMessage = selectedMessage,
                Search = search ?? "",
                ShowCompose = compose,
                Recipients = await GetRecipientsAsync(studentId)
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ComposeMessage(StudentMessagesViewModel model)
        {
            var studentId = CurrentUserId;

            if (studentId == 0)
            {
                return RedirectToAction("Login", "Account");
            }

            var student = await _context.Users.FirstOrDefaultAsync(u => u.UserId == studentId);

            var query = _context.Messages
                .Include(m => m.Sender)
                .Where(m => m.ReceiverId == studentId);

            if (!string.IsNullOrWhiteSpace(model.Search))
            {
                query = query.Where(m =>
                    m.Subject.Contains(model.Search) ||
                    m.Body.Contains(model.Search) ||
                    m.Sender.FullName.Contains(model.Search));
            }

            model.Messages = await query
                .OrderByDescending(m => m.SentAt)
                .Select(m => new StudentMessageItemViewModel
                {
                    MessageId = m.MessageId,
                    SenderName = m.Sender != null ? m.Sender.FullName : "Unknown Sender",
                    Subject = m.Subject,
                    Body = m.Body,
                    SentAt = m.SentAt,
                    IsRead = m.IsRead
                })
                .ToListAsync();

            model.StudentName = student?.FullName ?? User.Identity?.Name ?? "Student";
            model.ShowCompose = true;
            model.Recipients = await GetRecipientsAsync(studentId);

            if (!ModelState.IsValid)
            {
                return View("Messages", model);
            }

            if (!model.ReceiverId.HasValue)
            {
                ModelState.AddModelError("ReceiverId", "Please select a recipient.");
                return View("Messages", model);
            }

            var receiverExists = await _context.Users
                .AnyAsync(u => u.UserId == model.ReceiverId.Value && u.IsActive);

            if (!receiverExists)
            {
                ModelState.AddModelError("ReceiverId", "Selected recipient not found.");
                return View("Messages", model);
            }

            var message = new Message
            {
                SenderId = studentId,
                ReceiverId = model.ReceiverId.Value,
                Subject = model.Subject,
                Body = model.Body,
                IsRead = false,
                SentAt = DateTime.Now
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Message sent successfully.";
            return RedirectToAction("Messages");
        }
    }
}