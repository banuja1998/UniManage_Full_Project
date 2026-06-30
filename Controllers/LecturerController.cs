using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Security.Claims;
using System.Text;
using UniManage.Data;
using UniManage.Models;
using UniManage.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using UniManage.Data;
using UniManage.Models;
using UniManage.ViewModels;
namespace UniManage.Controllers
{
    [Authorize(Roles = "Lecturer")]
    public class LecturerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LecturerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            var lecturerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(lecturerIdClaim) || !int.TryParse(lecturerIdClaim, out int lecturerId))
            {
                return RedirectToAction("Login", "Account");
            }

            var lecturer = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == lecturerId);

            if (lecturer == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var courses = await _context.Courses
                .Where(c => c.LecturerId == lecturerId)
                .Include(c => c.Enrollments)
                .Include(c => c.Assignments)
                    .ThenInclude(a => a.Submissions)
                .ToListAsync();

            var courseIds = courses.Select(c => c.CourseId).ToList();

            var recentSubmissions = await _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.Assignment)
                .Where(s => s.Assignment != null && courseIds.Contains(s.Assignment.CourseId))
                .OrderByDescending(s => s.SubmittedAt)
                .Take(5)
                .ToListAsync();

            var allSubmissions = await _context.Submissions
                .Include(s => s.Assignment)
                .Where(s => s.Assignment != null && courseIds.Contains(s.Assignment.CourseId))
                .ToListAsync();

            var totalStudents = courses
                .SelectMany(c => c.Enrollments)
                .Select(e => e.StudentId)
                .Distinct()
                .Count();

            var pendingReviews = allSubmissions.Count(s => !s.Grade.HasValue);

            var gradedSubmissions = allSubmissions
                .Where(s => s.Grade.HasValue)
                .Select(s => s.Grade!.Value)
                .ToList();

            var averageGrade = gradedSubmissions.Any() ? gradedSubmissions.Average() : 0;

            var model = new LecturerDashboardViewModel
            {
                LecturerName = lecturer.FullName,
                TeachingCoursesCount = courses.Count,
                TotalStudentsCount = totalStudents,
                PendingReviewsCount = pendingReviews,
                AverageGrade = averageGrade,

                MyCourses = courses.Select(c =>
                {
                    var submissionsForCourse = c.Assignments?
                        .SelectMany(a => a.Submissions ?? new List<UniManage.Models.Submission>())
                        .ToList() ?? new List<UniManage.Models.Submission>();

                    var graded = submissionsForCourse
                        .Where(s => s.Grade.HasValue)
                        .Select(s => s.Grade!.Value)
                        .ToList();

                    return new LecturerCourseCardViewModel
                    {
                        CourseId = c.CourseId,
                        CourseCode = string.IsNullOrWhiteSpace(c.CourseCode) ? "N/A" : c.CourseCode,
                        CourseTitle = !string.IsNullOrWhiteSpace(c.Title) ? c.Title : c.CourseName,
                        Description = c.Description ?? "",
                        EnrolledStudents = c.Enrollments?.Count ?? 0,
                        PendingSubmissions = submissionsForCourse.Count(s => !s.Grade.HasValue),
                        AverageGrade = graded.Any() ? graded.Average() : 0
                    };
                }).ToList(),

                RecentSubmissions = recentSubmissions.Select(s => new RecentSubmissionViewModel
                {
                    SubmissionId = s.SubmissionId,
                    StudentName = s.Student?.FullName ?? "Unknown Student",
                    AssignmentTitle = s.Assignment?.Title ?? "Untitled Assignment",
                    SubmittedAt = s.SubmittedAt,
                    Grade = s.Grade
                }).ToList()
            };

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> CourseDetails(int id)
        {
            var lecturerIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(lecturerIdClaim))
                return RedirectToAction("Login", "Account");

            int lecturerId = int.Parse(lecturerIdClaim);

            var course = await _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Student)
                .Include(c => c.Assignments)
                    .ThenInclude(a => a.Submissions)
                .Include(c => c.Materials)
                .FirstOrDefaultAsync(c => c.CourseId == id && c.LecturerId == lecturerId);

            if (course == null)
                return NotFound();

            return View(course);
        }
    
    


public async Task<IActionResult> MyCourses()
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .Where(c => c.LecturerId == lecturerId && c.IsActive)
                .ToListAsync();

            return View(courses);
        }

        [HttpGet]
        public async Task<IActionResult> ManageCourse(int id)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var model = await BuildManageCourseViewModel(id, lecturerId);

            if (model == null)
            {
                TempData["Error"] = "Course not found or you are not allowed to access it.";
                return RedirectToAction(nameof(MyCourses));
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageCourse(LecturerManageCourseViewModel model)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.CourseId == model.CourseId &&
                                          c.LecturerId == lecturerId &&
                                          c.IsActive);

            if (course == null)
            {
                TempData["Error"] = "Course not found or you are not allowed to update it.";
                return RedirectToAction(nameof(MyCourses));
            }

            if (!ModelState.IsValid)
            {
                var vm = await BuildManageCourseViewModel(model.CourseId, lecturerId);
                if (vm == null)
                    return RedirectToAction(nameof(MyCourses));

                vm.CourseCode = model.CourseCode;
                vm.Title = model.Title;
                vm.CourseName = model.CourseName;
                vm.Description = model.Description;
                vm.Credits = model.Credits;
                vm.Capacity = model.Capacity;
                vm.ScheduleText = model.ScheduleText;

                return View(vm);
            }

            course.CourseCode = model.CourseCode?.Trim() ?? "";
            course.Title = model.Title?.Trim() ?? "";
            course.CourseName = model.CourseName?.Trim();
            course.Description = model.Description?.Trim();
            course.Credits = model.Credits;
            course.Capacity = model.Capacity;
            course.ScheduleText = model.ScheduleText?.Trim();
            course.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Course updated successfully.";
            return RedirectToAction(nameof(ManageCourse), new { id = model.CourseId });
        }


        // =========================
        // CREATE ASSIGNMENT - GET
        // =========================
        [HttpGet]
        public async Task<IActionResult> CreateAssignment(int? courseId)
        {
            var lecturerIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(lecturerIdClaim))
                return RedirectToAction("Login", "Account");

            int lecturerId = int.Parse(lecturerIdClaim);

            var lecturerCourses = await _context.Courses
                .Where(c => c.LecturerId == lecturerId)
                .OrderBy(c => c.Title)
                .ToListAsync();

            var vm = new CreateAssignmentViewModel
            {
                CourseId = courseId ?? 0,
                DueDate = DateTime.Now.AddDays(7)
            };

            ViewBag.CourseList = lecturerCourses.Select(c => new SelectListItem
            {
                Value = c.CourseId.ToString(),
                Text = $"{c.CourseCode} - {c.Title}"
            }).ToList();

            return View(vm);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAssignment(CreateAssignmentViewModel vm)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.CourseId == vm.CourseId &&
                                          c.LecturerId == lecturerId &&
                                          c.IsActive);

            if (course == null)
            {
                TempData["Error"] = "Course not found.";
                return RedirectToAction(nameof(MyCourses));
            }

            if (!ModelState.IsValid)
            {
                var lecturerCourses = await _context.Courses
                    .Where(c => c.LecturerId == lecturerId)
                    .ToListAsync();

                ViewBag.CourseList = lecturerCourses.Select(c => new SelectListItem
                {
                    Value = c.CourseId.ToString(),
                    Text = $"{c.CourseCode} - {c.Title}"
                }).ToList();

                return View(vm);
            }

            var assignment = new Assignment
            {
                CourseId = vm.CourseId,
                LecturerId = lecturerId,
                Title = vm.Title,
                Description = vm.Description,
                DueDate = vm.DueDate,
                TotalPoints = vm.TotalPoints,
                CreatedAt = DateTime.Now
            };

            _context.Assignments.Add(assignment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment created successfully.";

            return RedirectToAction(nameof(ManageCourse), new { id = vm.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> EditAssignment(int id)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == id &&
                                          a.Course != null &&
                                          a.Course.LecturerId == lecturerId &&
                                          a.Course.IsActive);

            if (assignment == null)
            {
                TempData["Error"] = "Assignment not found.";
                return RedirectToAction(nameof(MyCourses));
            }

            var model = new AssignmentFormViewModel
            {
                AssignmentId = assignment.AssignmentId,
                Title = assignment.Title,
                Description = assignment.Description,
                DueDate = assignment.DueDate,
                TotalPoints = assignment.TotalPoints
            };

            ViewBag.CourseId = assignment.CourseId;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAssignment(int courseId, AssignmentFormViewModel model)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == model.AssignmentId &&
                                          a.Course != null &&
                                          a.Course.LecturerId == lecturerId &&
                                          a.Course.IsActive);

            if (assignment == null)
            {
                TempData["Error"] = "Assignment not found.";
                return RedirectToAction(nameof(MyCourses));
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseId = courseId;
                return View(model);
            }

            assignment.Title = model.Title?.Trim() ?? "";
            assignment.Description = model.Description?.Trim();
            assignment.DueDate = model.DueDate;
            assignment.TotalPoints = model.TotalPoints;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment updated successfully.";
            return RedirectToAction(nameof(ManageCourse), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAssignment(int id, int courseId)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == id &&
                                          a.Course != null &&
                                          a.Course.LecturerId == lecturerId &&
                                          a.Course.IsActive);

            if (assignment == null)
            {
                TempData["Error"] = "Assignment not found.";
                return RedirectToAction(nameof(ManageCourse), new { id = courseId });
            }

            _context.Assignments.Remove(assignment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment deleted successfully.";
            return RedirectToAction(nameof(ManageCourse), new { id = courseId });
        }

        [HttpGet]
        public async Task<IActionResult> Submissions(string filter = "all")
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            IQueryable<Submission> query = _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Course)
                .Where(s => s.Assignment != null &&
                            s.Assignment.Course != null &&
                            s.Assignment.Course.LecturerId == lecturerId);

            filter = (filter ?? "all").ToLower();

            if (filter == "pending")
                query = query.Where(s => !s.Grade.HasValue);
            else if (filter == "graded")
                query = query.Where(s => s.Grade.HasValue);

            var submissions = await query
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync();

            ViewBag.CurrentFilter = filter;

            return View(submissions);
        }

        [HttpGet]
        public async Task<IActionResult> GradeSubmission(int id)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Course)
                .FirstOrDefaultAsync(s => s.SubmissionId == id &&
                                          s.Assignment != null &&
                                          s.Assignment.Course != null &&
                                          s.Assignment.Course.LecturerId == lecturerId);

            if (submission == null)
            {
                TempData["Error"] = "Submission not found or you are not allowed to grade it.";
                return RedirectToAction(nameof(Submissions));
            }

            return View(submission);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GradeSubmission(int id, decimal? grade, string? feedback)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Course)
                .FirstOrDefaultAsync(s => s.SubmissionId == id &&
                                          s.Assignment != null &&
                                          s.Assignment.Course != null &&
                                          s.Assignment.Course.LecturerId == lecturerId);

            if (submission == null)
            {
                TempData["Error"] = "Submission not found or you are not allowed to grade it.";
                return RedirectToAction(nameof(Submissions));
            }

            submission.Grade = grade;
            submission.Feedback = feedback;
            submission.GradedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Submission graded successfully.";
            return RedirectToAction(nameof(Submissions));
        }

        [HttpGet]
        public async Task<IActionResult> Messages(int? id = null, bool compose = false)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == lecturerId || m.ReceiverId == lecturerId)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            var users = await _context.Users
                .Where(u => u.UserId != lecturerId && u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var selectedMessage = id.HasValue
                ? messages.FirstOrDefault(m => m.MessageId == id.Value)
                : null;

            if (selectedMessage != null &&
                selectedMessage.ReceiverId == lecturerId &&
                !selectedMessage.IsRead)
            {
                selectedMessage.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var vm = new LecturerMessagesViewModel
            {
                Messages = messages,
                Users = users,
                SelectedMessage = compose ? null : selectedMessage,
                ComposeMode = compose,
                NewMessage = new CreateMessageViewModel()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(LecturerMessagesViewModel model)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var users = await _context.Users
                .Where(u => u.UserId != lecturerId && u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == lecturerId || m.ReceiverId == lecturerId)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            model ??= new LecturerMessagesViewModel();
            model.NewMessage ??= new CreateMessageViewModel();

            if (!ModelState.IsValid)
            {
                model.Messages = messages;
                model.Users = users;
                model.ComposeMode = true;
                model.SelectedMessage = null;
                return View("Messages", model);
            }

            var receiver = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == model.NewMessage.ReceiverId && u.IsActive);

            if (receiver == null)
            {
                ModelState.AddModelError("NewMessage.ReceiverId", "Selected recipient was not found.");
                model.Messages = messages;
                model.Users = users;
                model.ComposeMode = true;
                model.SelectedMessage = null;
                return View("Messages", model);
            }

            var message = new Message
            {
                SenderId = lecturerId,
                ReceiverId = model.NewMessage.ReceiverId,
                Subject = model.NewMessage.Subject?.Trim() ?? "",
                Body = model.NewMessage.Body?.Trim() ?? "",
                SentAt = DateTime.Now,
                IsRead = false
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Message sent successfully.";
            return RedirectToAction(nameof(Messages));
        }

        [HttpGet]
        public async Task<IActionResult> Reports()
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var myCourses = await _context.Courses
                .Include(c => c.Enrollments)
                .Include(c => c.Assignments)
                .Where(c => c.LecturerId == lecturerId && c.IsActive)
                .ToListAsync();

            var submissions = await _context.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Course)
                .Include(s => s.Student)
                .Where(s => s.Assignment != null &&
                            s.Assignment.Course != null &&
                            s.Assignment.Course.LecturerId == lecturerId)
                .ToListAsync();

            var model = new LecturerReportsViewModel
            {
                TotalCourses = myCourses.Count,
                TotalStudents = myCourses
                    .SelectMany(c => c.Enrollments)
                    .Select(e => e.StudentId)
                    .Distinct()
                    .Count(),
                TotalAssignments = myCourses.Sum(c => c.Assignments.Count),
                TotalSubmissions = submissions.Count,
                GradedSubmissions = submissions.Count(s => s.Grade.HasValue),
                PendingSubmissions = submissions.Count(s => !s.Grade.HasValue),
                AverageGrade = submissions.Any(s => s.Grade.HasValue)
                    ? submissions.Where(s => s.Grade.HasValue).Average(s => s.Grade ?? 0)
                    : 0,
                CourseReports = myCourses.Select(c => new LecturerCourseReportItemViewModel
                {
                    CourseId = c.CourseId,
                    CourseCode = c.CourseCode ?? "",
                    Title = c.Title ?? "",
                    StudentCount = c.Enrollments?.Count ?? 0,
                    AssignmentCount = c.Assignments?.Count ?? 0
                }).OrderBy(c => c.CourseCode).ToList()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportReportsCsv()
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var myCourses = await _context.Courses
                .Include(c => c.Enrollments)
                .Include(c => c.Assignments)
                .Where(c => c.LecturerId == lecturerId && c.IsActive)
                .OrderBy(c => c.CourseCode)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Course Code,Title,Students,Assignments");

            foreach (var course in myCourses)
            {
                var courseCode = EscapeCsv(course.CourseCode ?? "");
                var title = EscapeCsv(course.Title ?? "");
                var studentCount = course.Enrollments?.Count ?? 0;
                var assignmentCount = course.Assignments?.Count ?? 0;

                sb.AppendLine($"{courseCode},{title},{studentCount},{assignmentCount}");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = $"Lecturer_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(bytes, "text/csv", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadReportsPdf()
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var lecturer = await _context.Users.FirstOrDefaultAsync(u => u.UserId == lecturerId);

            var myCourses = await _context.Courses
                .Include(c => c.Enrollments)
                .Include(c => c.Assignments)
                .Where(c => c.LecturerId == lecturerId && c.IsActive)
                .OrderBy(c => c.CourseCode)
                .ToListAsync();

            var submissions = await _context.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Course)
                .Include(s => s.Student)
                .Where(s => s.Assignment != null &&
                            s.Assignment.Course != null &&
                            s.Assignment.Course.LecturerId == lecturerId)
                .ToListAsync();

            var totalCourses = myCourses.Count;
            var totalStudents = myCourses
                .SelectMany(c => c.Enrollments)
                .Select(e => e.StudentId)
                .Distinct()
                .Count();
            var totalAssignments = myCourses.Sum(c => c.Assignments.Count);
            var totalSubmissions = submissions.Count;
            var gradedSubmissions = submissions.Count(s => s.Grade.HasValue);
            var pendingSubmissions = submissions.Count(s => !s.Grade.HasValue);
            var averageGrade = submissions.Any(s => s.Grade.HasValue)
                ? submissions.Where(s => s.Grade.HasValue).Average(s => s.Grade ?? 0)
                : 0;

            QuestPDF.Settings.License = LicenseType.Community;

            var pdfBytes = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(column =>
                    {
                        column.Item().Text("Lecturer Reports").FontSize(20).Bold();
                        column.Item().Text($"Lecturer: {lecturer?.FullName ?? "Unknown"}");
                        column.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy hh:mm tt}");
                    });

                    page.Content().PaddingVertical(15).Column(column =>
                    {
                        column.Spacing(12);

                        column.Item().Text("Summary").FontSize(15).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Cell().Element(CellStyle).Text("Total Courses");
                            table.Cell().Element(CellStyle).Text(totalCourses.ToString());

                            table.Cell().Element(CellStyle).Text("Total Students");
                            table.Cell().Element(CellStyle).Text(totalStudents.ToString());

                            table.Cell().Element(CellStyle).Text("Total Assignments");
                            table.Cell().Element(CellStyle).Text(totalAssignments.ToString());

                            table.Cell().Element(CellStyle).Text("Total Submissions");
                            table.Cell().Element(CellStyle).Text(totalSubmissions.ToString());

                            table.Cell().Element(CellStyle).Text("Graded Submissions");
                            table.Cell().Element(CellStyle).Text(gradedSubmissions.ToString());

                            table.Cell().Element(CellStyle).Text("Pending Submissions");
                            table.Cell().Element(CellStyle).Text(pendingSubmissions.ToString());

                            table.Cell().Element(CellStyle).Text("Average Grade");
                            table.Cell().Element(CellStyle).Text(averageGrade.ToString("0.00"));
                        });

                        column.Item().PaddingTop(10).Text("Course Summary").FontSize(15).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCellStyle).Text("Course Code").Bold();
                                header.Cell().Element(HeaderCellStyle).Text("Title").Bold();
                                header.Cell().Element(HeaderCellStyle).Text("Students").Bold();
                                header.Cell().Element(HeaderCellStyle).Text("Assignments").Bold();
                            });

                            foreach (var course in myCourses)
                            {
                                table.Cell().Element(CellStyle).Text(course.CourseCode ?? "");
                                table.Cell().Element(CellStyle).Text(course.Title ?? "");
                                table.Cell().Element(CellStyle).Text((course.Enrollments?.Count ?? 0).ToString());
                                table.Cell().Element(CellStyle).Text((course.Assignments?.Count ?? 0).ToString());
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("UniManage - Lecturer Report | Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf();

            var fileName = $"Lecturer_Report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        private async Task<LecturerManageCourseViewModel?> BuildManageCourseViewModel(int courseId, int lecturerId)
        {
            var course = await _context.Courses
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Student)
                .Include(c => c.Assignments)
                    .ThenInclude(a => a.Submissions)
                .FirstOrDefaultAsync(c => c.CourseId == courseId &&
                                          c.LecturerId == lecturerId &&
                                          c.IsActive);

            if (course == null)
                return null;

            return new LecturerManageCourseViewModel
            {
                CourseId = course.CourseId,
                CourseCode = course.CourseCode ?? "",
                Title = course.Title ?? "",
                CourseName = course.CourseName,
                Description = course.Description,
                Credits = course.Credits,
                Capacity = course.Capacity,
                ScheduleText = course.ScheduleText,
                Students = course.Enrollments.Select(e => new StudentCourseItemViewModel
                {
                    StudentId = e.StudentId,
                    FullName = e.Student != null ? e.Student.FullName : "",
                    Email = e.Student != null ? e.Student.Email : "",
                    RegistrationNumber = e.Student != null ? e.Student.RegistrationNumber : ""
                }).ToList(),
                Assignments = course.Assignments
                    .OrderBy(a => a.DueDate)
                    .Select(a => new AssignmentItemViewModel
                    {
                        AssignmentId = a.AssignmentId,
                        Title = a.Title,
                        Description = a.Description,
                        DueDate = a.DueDate,
                        TotalPoints = a.TotalPoints,
                        SubmissionCount = a.Submissions.Count
                    }).ToList(),
                NewAssignment = new AssignmentFormViewModel
                {
                    DueDate = DateTime.Now.AddDays(7),
                    TotalPoints = 100
                }
            };
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "\"\"";

            value = value.Replace("\"", "\"\"");
            return $"\"{value}\"";
        }

        private static QuestPDF.Infrastructure.IContainer CellStyle(QuestPDF.Infrastructure.IContainer container)
        {
            return container
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(6);
        }

        private static QuestPDF.Infrastructure.IContainer HeaderCellStyle(QuestPDF.Infrastructure.IContainer container)
        {
            return container
                .Background(Colors.Grey.Lighten3)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(6);
        }
        // =========================
        // UPLOAD MATERIAL - GET
        // =========================
        [HttpGet]
        public async Task<IActionResult> UploadMaterial(int? courseId)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var lecturerCourses = await _context.Courses
                .Where(c => c.LecturerId == lecturerId && c.IsActive)
                .OrderBy(c => c.Title)
                .ToListAsync();

            var vm = new UploadMaterialViewModel
            {
                CourseId = courseId ?? 0
            };

            ViewBag.CourseList = lecturerCourses.Select(c => new SelectListItem
            {
                Value = c.CourseId.ToString(),
                Text = $"{c.CourseCode} - {c.Title}"
            }).ToList();

            return View(vm);
        }
        // =========================
        // UPLOAD MATERIAL - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadMaterial(UploadMaterialViewModel vm)
        {
            int lecturerId = GetLoggedInUserId();
            if (lecturerId == 0)
                return RedirectToAction("Login", "Account");

            var lecturerCourses = await _context.Courses
                .Where(c => c.LecturerId == lecturerId && c.IsActive)
                .OrderBy(c => c.Title)
                .ToListAsync();

            var course = lecturerCourses.FirstOrDefault(c => c.CourseId == vm.CourseId);
            if (course == null)
            {
                TempData["Error"] = "Course not found.";
                return RedirectToAction(nameof(MyCourses));
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseList = lecturerCourses.Select(c => new SelectListItem
                {
                    Value = c.CourseId.ToString(),
                    Text = $"{c.CourseCode} - {c.Title}"
                }).ToList();

                return View(vm);
            }

            string uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
            Directory.CreateDirectory(uploadFolder);

            string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(vm.File!.FileName);
            string fullPath = Path.Combine(uploadFolder, uniqueFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await vm.File.CopyToAsync(stream);
            }

            var material = new CourseMaterial
            {
                CourseId = vm.CourseId,
                LecturerId = lecturerId,
                Title = vm.Title.Trim(),
                FilePath = "/uploads/materials/" + uniqueFileName
            };

            _context.CourseMaterials.Add(material);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Material uploaded successfully.";
            return RedirectToAction(nameof(ManageCourse), new { id = vm.CourseId });
        }

        // =========================
        // VIEW STUDENTS
        // =========================
        [HttpGet]
        public async Task<IActionResult> Students(int? courseId)
        {
            var lecturerIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(lecturerIdClaim))
                return RedirectToAction("Login", "Account");

            int lecturerId = int.Parse(lecturerIdClaim);

            // Get courses taught by lecturer
            var courses = await _context.Courses
                .Where(c => c.LecturerId == lecturerId)
                .ToListAsync();

            // If no course selected, pick first
            if (courseId == null && courses.Any())
                courseId = courses.First().CourseId;

            var students = await _context.Enrollments
                .Where(e => e.CourseId == courseId)
                .Include(e => e.Student)
                .Select(e => e.Student)
                .ToListAsync();

            ViewBag.Courses = courses;
            ViewBag.SelectedCourseId = courseId;

            return View(students);
        }


        private int GetLoggedInUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out int userId) ? userId : 0;
        }
    }
}