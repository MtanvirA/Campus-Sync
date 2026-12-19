using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController : Controller
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly IAcademicManagementService _academicService;
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDashboardService _dashboardService;
    private readonly IReportingService _reportingService;
    private readonly UserManager<ApplicationUser>? _userManager;
    private readonly INoticeService? _noticeService;
    private readonly INotificationService? _notificationService;

    private static readonly System.Text.Json.JsonSerializerOptions CamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
    };

    private IActionResult JsonCamel<T>(T data, int statusCode = StatusCodes.Status200OK)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(data, CamelCaseJsonOptions);
        return new ContentResult
        {
            Content = json,
            ContentType = "application/json",
            StatusCode = statusCode
        };
    }

    public AdminController(
        CampusSyncDbContext dbContext,
        IAcademicManagementService academicService,
        IAuditService auditService,
        ICurrentUserService currentUserService,
        IDashboardService dashboardService,
        IReportingService reportingService,
        UserManager<ApplicationUser>? userManager = null,
        INoticeService? noticeService = null,
        INotificationService? notificationService = null)
    {
        _dbContext = dbContext;
        _academicService = academicService;
        _auditService = auditService;
        _currentUserService = currentUserService;
        _dashboardService = dashboardService;
        _reportingService = reportingService;
        _userManager = userManager;
        _noticeService = noticeService;
        _notificationService = notificationService;
    }

    #region Dashboard
    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        var model = await _dashboardService.GetAdminDashboardAsync(userId, ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DashboardData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        var model = await _dashboardService.GetAdminDashboardAsync(userId, ct);
        return JsonCamel(new { success = true, data = model });
    }
    #endregion

    #region Departments
    [HttpGet]
    public async Task<IActionResult> Departments(CancellationToken ct)
    {
        var departments = await _academicService.GetDepartmentsAsync(ct);
        return View(departments);
    }

    [HttpGet]
    public IActionResult CreateDepartment()
    {
        return View(new DepartmentCreateEditViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(DepartmentCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _academicService.CreateDepartmentAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create department.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Department '{model.Code}' created successfully.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpGet]
    public async Task<IActionResult> EditDepartment(int id, CancellationToken ct)
    {
        var department = await _academicService.GetDepartmentByIdAsync(id, ct);
        if (department == null) return NotFound();

        var model = new DepartmentCreateEditViewModel
        {
            DepartmentId = department.DepartmentId,
            Code = department.Code,
            Name = department.Name,
            Faculty = department.Faculty,
            IsActive = department.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDepartment(DepartmentCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _academicService.UpdateDepartmentAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update department.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Department '{model.Code}' updated successfully.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDepartmentStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleDepartmentStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Department status toggled.";
        return RedirectToAction(nameof(Departments));
    }
    #endregion

    #region Semesters
    [HttpGet]
    public async Task<IActionResult> Semesters(CancellationToken ct)
    {
        var semesters = await _academicService.GetSemestersAsync(ct);
        return View(semesters);
    }

    [HttpGet]
    public IActionResult CreateSemester()
    {
        return View(new SemesterCreateEditViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSemester(SemesterCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _academicService.CreateSemesterAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create semester.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Semester '{model.Title}' ({model.Batch}) created.";
        return RedirectToAction(nameof(Semesters));
    }

    [HttpGet]
    public async Task<IActionResult> EditSemester(int id, CancellationToken ct)
    {
        var semester = await _academicService.GetSemesterByIdAsync(id, ct);
        if (semester == null) return NotFound();

        var model = new SemesterCreateEditViewModel
        {
            SemesterId = semester.SemesterId,
            SemesterNumber = semester.SemesterNumber,
            Batch = semester.Batch,
            AcademicYear = semester.AcademicYear,
            Title = semester.Title,
            StartDate = semester.StartDate,
            EndDate = semester.EndDate,
            IsActive = semester.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSemester(SemesterCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _academicService.UpdateSemesterAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update semester.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Semester '{model.Title}' updated.";
        return RedirectToAction(nameof(Semesters));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateSemester(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ActivateSemesterAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Semester marked active for dynamic routine scheduling (BR-14).";
        return RedirectToAction(nameof(Semesters));
    }
    #endregion

    #region Courses
    [HttpGet]
    public async Task<IActionResult> Courses(int? departmentId, CancellationToken ct)
    {
        ViewBag.Departments = await GetDepartmentSelectListAsync(departmentId, ct);
        var courses = await _academicService.GetCoursesAsync(departmentId, ct);
        return View(courses);
    }

    [HttpGet]
    public async Task<IActionResult> CreateCourse(CancellationToken ct)
    {
        var model = new CourseCreateEditViewModel
        {
            Departments = await GetDepartmentSelectListAsync(null, ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCourse(CourseCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.CreateCourseAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create course.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Course '{model.CourseCode}' created successfully.";
        return RedirectToAction(nameof(Courses));
    }

    [HttpGet]
    public async Task<IActionResult> EditCourse(int id, CancellationToken ct)
    {
        var course = await _academicService.GetCourseByIdAsync(id, ct);
        if (course == null) return NotFound();

        var model = new CourseCreateEditViewModel
        {
            CourseId = course.CourseId,
            DepartmentId = course.DepartmentId,
            CourseCode = course.CourseCode,
            CourseTitle = course.CourseTitle,
            Credits = course.Credits,
            SemesterNumber = course.SemesterNumber,
            CourseType = course.CourseType,
            IsActive = course.IsActive,
            Departments = await GetDepartmentSelectListAsync(course.DepartmentId, ct)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCourse(CourseCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.UpdateCourseAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update course.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Course '{model.CourseCode}' updated.";
        return RedirectToAction(nameof(Courses));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCourseStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleCourseStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Course status toggled.";
        return RedirectToAction(nameof(Courses));
    }
    #endregion

    #region Sections
    [HttpGet]
    public async Task<IActionResult> Sections(int? departmentId, int? semesterId, CancellationToken ct)
    {
        ViewBag.Departments = await GetDepartmentSelectListAsync(departmentId, ct);
        ViewBag.Semesters = await GetSemesterSelectListAsync(semesterId, ct);
        var sections = await _academicService.GetSectionsAsync(departmentId, semesterId, ct);
        return View(sections);
    }

    [HttpGet]
    public async Task<IActionResult> CreateSection(CancellationToken ct)
    {
        var model = new SectionCreateEditViewModel
        {
            Departments = await GetDepartmentSelectListAsync(null, ct),
            Semesters = await GetSemesterSelectListAsync(null, ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSection(SectionCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.CreateSectionAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create section.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Section '{model.SectionName}' created successfully.";
        return RedirectToAction(nameof(Sections));
    }

    [HttpGet]
    public async Task<IActionResult> EditSection(int id, CancellationToken ct)
    {
        var section = await _academicService.GetSectionByIdAsync(id, ct);
        if (section == null) return NotFound();

        var model = new SectionCreateEditViewModel
        {
            SectionId = section.SectionId,
            DepartmentId = section.DepartmentId,
            SemesterId = section.SemesterId,
            SectionName = section.SectionName,
            ClassRepresentativeUserId = section.ClassRepresentativeUserId,
            IsActive = section.IsActive,
            Departments = await GetDepartmentSelectListAsync(section.DepartmentId, ct),
            Semesters = await GetSemesterSelectListAsync(section.SemesterId, ct),
            AvailableStudents = await GetStudentUsersSelectListAsync(section.SectionId, section.ClassRepresentativeUserId, ct)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSection(SectionCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.AvailableStudents = await GetStudentUsersSelectListAsync(model.SectionId, model.ClassRepresentativeUserId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.UpdateSectionAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update section.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.AvailableStudents = await GetStudentUsersSelectListAsync(model.SectionId, model.ClassRepresentativeUserId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Section '{model.SectionName}' updated.";
        return RedirectToAction(nameof(Sections));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignCR(int sectionId, int? studentUserId, CancellationToken ct)
    {
        var (success, error) = await _academicService.AssignClassRepresentativeAsync(sectionId, studentUserId, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Class Representative assignment updated (BR-08).";
        return RedirectToAction(nameof(Sections));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSectionStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleSectionStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Section status toggled.";
        return RedirectToAction(nameof(Sections));
    }
    #endregion

    #region Teachers
    [HttpGet]
    public async Task<IActionResult> Teachers(int? departmentId, CancellationToken ct)
    {
        ViewBag.Departments = await GetDepartmentSelectListAsync(departmentId, ct);
        var teachers = await _academicService.GetTeachersAsync(departmentId, ct);
        return View(teachers);
    }

    [HttpGet]
    public async Task<IActionResult> CreateTeacher(CancellationToken ct)
    {
        var model = new TeacherCreateViewModel
        {
            Departments = await GetDepartmentSelectListAsync(null, ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTeacher(TeacherCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.CreateTeacherAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create teacher account.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Teacher '{model.FullName}' registered successfully.";
        return RedirectToAction(nameof(Teachers));
    }

    [HttpGet]
    public async Task<IActionResult> EditTeacher(int id, CancellationToken ct)
    {
        var teacher = await _academicService.GetTeacherByIdAsync(id, ct);
        if (teacher == null) return NotFound();

        var model = new TeacherEditViewModel
        {
            TeacherId = teacher.TeacherId,
            UserId = teacher.UserId,
            FullName = teacher.User.FullName,
            Initials = teacher.LecturerInitials ?? teacher.User.Initials,
            DepartmentId = teacher.DepartmentId,
            Designation = teacher.Designation,
            OfficeRoom = teacher.OfficeRoom,
            Status = teacher.Status,
            IsUserActive = teacher.User.IsActive,
            Departments = await GetDepartmentSelectListAsync(teacher.DepartmentId, ct)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTeacher(TeacherEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.UpdateTeacherAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update teacher.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Teacher '{model.FullName}' updated.";
        return RedirectToAction(nameof(Teachers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleTeacherStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleTeacherStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Teacher status toggled.";
        return RedirectToAction(nameof(Teachers));
    }
    #endregion

    #region Students
    [HttpGet]
    public async Task<IActionResult> Students(int? sectionId, int? departmentId, CancellationToken ct)
    {
        ViewBag.Sections = await GetSectionSelectListAsync(sectionId, ct);
        ViewBag.Departments = await GetDepartmentSelectListAsync(departmentId, ct);
        var students = await _academicService.GetStudentsAsync(sectionId, departmentId, ct);
        return View(students);
    }

    [HttpGet]
    public async Task<IActionResult> CreateStudent(CancellationToken ct)
    {
        var model = new StudentCreateViewModel
        {
            Departments = await GetDepartmentSelectListAsync(null, ct),
            Semesters = await GetSemesterSelectListAsync(null, ct),
            Sections = await GetSectionSelectListAsync(null, ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStudent(StudentCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.CreateStudentAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create student account.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Student '{model.FullName}' (Roll: {model.StudentIdNumber}) registered successfully.";
        return RedirectToAction(nameof(Students));
    }

    [HttpGet]
    public async Task<IActionResult> EditStudent(int id, CancellationToken ct)
    {
        var student = await _academicService.GetStudentByIdAsync(id, ct);
        if (student == null) return NotFound();

        var model = new StudentEditViewModel
        {
            StudentId = student.StudentId,
            UserId = student.UserId,
            StudentIdNumber = student.StudentIdNumber,
            FullName = student.User.FullName,
            DepartmentId = student.DepartmentId,
            SemesterId = student.SemesterId,
            SectionId = student.SectionId,
            EnrollmentSession = student.EnrollmentSession,
            Status = student.Status,
            IsUserActive = student.User.IsActive,
            Departments = await GetDepartmentSelectListAsync(student.DepartmentId, ct),
            Semesters = await GetSemesterSelectListAsync(student.SemesterId, ct),
            Sections = await GetSectionSelectListAsync(student.SectionId, ct)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStudent(StudentEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.UpdateStudentAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update student.");
            model.Departments = await GetDepartmentSelectListAsync(model.DepartmentId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Student '{model.FullName}' updated.";
        return RedirectToAction(nameof(Students));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStudentStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleStudentStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Student status toggled.";
        return RedirectToAction(nameof(Students));
    }
    #endregion

    #region Rooms & Laboratories
    [HttpGet]
    public async Task<IActionResult> Rooms(string? type, CancellationToken ct)
    {
        ViewBag.CurrentType = type;
        var rooms = await _academicService.GetRoomsAsync(type, ct);
        return View(rooms);
    }

    [HttpGet]
    public IActionResult CreateRoom()
    {
        return View(new RoomCreateEditViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRoom(RoomCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _academicService.CreateRoomAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create room.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Room '{model.RoomNumber}' ({model.Type}) registered successfully.";
        return RedirectToAction(nameof(Rooms));
    }

    [HttpGet]
    public async Task<IActionResult> EditRoom(int id, CancellationToken ct)
    {
        var room = await _academicService.GetRoomByIdAsync(id, ct);
        if (room == null) return NotFound();

        var model = new RoomCreateEditViewModel
        {
            RoomId = room.RoomId,
            RoomNumber = room.RoomNumber,
            Building = room.Building,
            Type = room.Type,
            Capacity = room.Capacity,
            IsAvailable = room.IsAvailable
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRoom(RoomCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _academicService.UpdateRoomAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update room.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Room '{model.RoomNumber}' updated.";
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRoomStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleRoomStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Room status toggled.";
        return RedirectToAction(nameof(Rooms));
    }
    #endregion

    #region Teacher Assignments (CourseOfferings)
    [HttpGet]
    public async Task<IActionResult> Offerings(int? semesterId, int? departmentId, int? sectionId, CancellationToken ct)
    {
        ViewBag.Semesters = await GetSemesterSelectListAsync(semesterId, ct);
        ViewBag.Departments = await GetDepartmentSelectListAsync(departmentId, ct);
        ViewBag.Sections = await GetSectionSelectListAsync(sectionId, ct);

        var offerings = await _academicService.GetCourseOfferingsAsync(semesterId, departmentId, sectionId, ct);
        return View(offerings);
    }

    [HttpGet]
    public async Task<IActionResult> CreateOffering(CancellationToken ct)
    {
        var model = new CourseOfferingCreateEditViewModel
        {
            Courses = await GetCourseSelectListAsync(null, ct),
            Semesters = await GetSemesterSelectListAsync(null, ct),
            Sections = await GetSectionSelectListAsync(null, ct),
            Teachers = await GetTeacherSelectListAsync(null, ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOffering(CourseOfferingCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Courses = await GetCourseSelectListAsync(model.CourseId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            model.Teachers = await GetTeacherSelectListAsync(model.PrimaryTeacherId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.CreateCourseOfferingAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to create course offering.");
            model.Courses = await GetCourseSelectListAsync(model.CourseId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            model.Teachers = await GetTeacherSelectListAsync(model.PrimaryTeacherId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Teacher assigned to course offering successfully.";
        return RedirectToAction(nameof(Offerings));
    }

    [HttpGet]
    public async Task<IActionResult> EditOffering(int id, CancellationToken ct)
    {
        var offering = await _academicService.GetCourseOfferingByIdAsync(id, ct);
        if (offering == null) return NotFound();

        var model = new CourseOfferingCreateEditViewModel
        {
            OfferingId = offering.OfferingId,
            CourseId = offering.CourseId,
            SemesterId = offering.SemesterId,
            SectionId = offering.SectionId,
            PrimaryTeacherId = offering.PrimaryTeacherId,
            MaxStudents = offering.MaxStudents,
            IsActive = offering.IsActive,
            Courses = await GetCourseSelectListAsync(offering.CourseId, ct),
            Semesters = await GetSemesterSelectListAsync(offering.SemesterId, ct),
            Sections = await GetSectionSelectListAsync(offering.SectionId, ct),
            Teachers = await GetTeacherSelectListAsync(offering.PrimaryTeacherId, ct)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditOffering(CourseOfferingCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Courses = await GetCourseSelectListAsync(model.CourseId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            model.Teachers = await GetTeacherSelectListAsync(model.PrimaryTeacherId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.UpdateCourseOfferingAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to update offering.");
            model.Courses = await GetCourseSelectListAsync(model.CourseId, ct);
            model.Semesters = await GetSemesterSelectListAsync(model.SemesterId, ct);
            model.Sections = await GetSectionSelectListAsync(model.SectionId, ct);
            model.Teachers = await GetTeacherSelectListAsync(model.PrimaryTeacherId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Teacher assignment updated.";
        return RedirectToAction(nameof(Offerings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleOfferingStatus(int id, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleCourseOfferingStatusAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Offering status toggled.";
        return RedirectToAction(nameof(Offerings));
    }
    #endregion

    #region Enrollments
    [HttpGet]
    public async Task<IActionResult> Enrollments(int? offeringId, int? studentId, CancellationToken ct)
    {
        IEnumerable<CourseEnrollmentItemViewModel> enrollments;
        if (offeringId.HasValue)
        {
            enrollments = await _academicService.GetEnrollmentsByOfferingAsync(offeringId.Value, ct);
            ViewBag.OfferingId = offeringId.Value;
        }
        else if (studentId.HasValue)
        {
            enrollments = await _academicService.GetEnrollmentsByStudentAsync(studentId.Value, ct);
            ViewBag.StudentId = studentId.Value;
        }
        else
        {
            // Default to all active enrollments
            enrollments = await _dbContext.CourseEnrollments
                .Include(ce => ce.Student).ThenInclude(s => s.User)
                .Include(ce => ce.CourseOffering).ThenInclude(co => co.Course)
                .Include(ce => ce.CourseOffering).ThenInclude(co => co.Section)
                .OrderByDescending(ce => ce.EnrolledAt)
                .Take(50)
                .Select(ce => new CourseEnrollmentItemViewModel
                {
                    EnrollmentId = ce.EnrollmentId,
                    StudentId = ce.StudentId,
                    StudentIdNumber = ce.Student.StudentIdNumber,
                    StudentName = ce.Student.User.FullName,
                    OfferingId = ce.OfferingId,
                    CourseCode = ce.CourseOffering.Course.CourseCode,
                    CourseTitle = ce.CourseOffering.Course.CourseTitle,
                    SectionName = ce.CourseOffering.Section.SectionName,
                    EnrolledAt = ce.EnrolledAt,
                    Status = ce.Status
                })
                .ToListAsync(ct);
        }

        return View(enrollments);
    }

    [HttpGet]
    public async Task<IActionResult> CreateEnrollment(int? offeringId, CancellationToken ct)
    {
        var model = new CourseEnrollmentCreateViewModel
        {
            OfferingId = offeringId ?? 0,
            CourseOfferings = await GetOfferingSelectListAsync(offeringId, ct),
            Students = await GetStudentSelectListAsync(null, ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEnrollment(CourseEnrollmentCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.CourseOfferings = await GetOfferingSelectListAsync(model.OfferingId, ct);
            model.Students = await GetStudentSelectListAsync(model.StudentId, ct);
            return View(model);
        }

        var (success, error) = await _academicService.EnrollStudentAsync(model.OfferingId, model.StudentId, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Failed to enroll student.");
            model.CourseOfferings = await GetOfferingSelectListAsync(model.OfferingId, ct);
            model.Students = await GetStudentSelectListAsync(model.StudentId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Student enrolled successfully (BR-09).";
        return RedirectToAction(nameof(Enrollments), new { offeringId = model.OfferingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DropEnrollment(int id, int? offeringId, CancellationToken ct)
    {
        var (success, error) = await _academicService.DropEnrollmentAsync(id, ct);
        if (!success) TempData["ErrorMessage"] = error;
        else TempData["SuccessMessage"] = "Enrollment removed.";
        return RedirectToAction(nameof(Enrollments), new { offeringId });
    }
    #endregion

    #region Audit Logs
    [HttpGet]
    public async Task<IActionResult> AuditLogs(CancellationToken ct)
    {
        var logs = await _auditService.GetRecentAuditLogsAsync(100, ct);
        return View(logs);
    }
    #endregion

    #region SelectList Helpers
    private async Task<IEnumerable<SelectListItem>> GetDepartmentSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.Code)
            .Select(d => new SelectListItem
            {
                Value = d.DepartmentId.ToString(),
                Text = $"{d.Code} - {d.Name}",
                Selected = selectedId.HasValue && d.DepartmentId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetSemesterSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.Semesters
            .OrderByDescending(s => s.IsActive)
            .ThenByDescending(s => s.AcademicYear)
            .Select(s => new SelectListItem
            {
                Value = s.SemesterId.ToString(),
                Text = $"{s.Title} ({s.Batch}) {(s.IsActive ? "[ACTIVE]" : "")}",
                Selected = selectedId.HasValue && s.SemesterId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetSectionSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.Sections
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .Where(s => s.IsActive)
            .OrderBy(s => s.Department.Code).ThenBy(s => s.SectionName)
            .Select(s => new SelectListItem
            {
                Value = s.SectionId.ToString(),
                Text = $"{s.Department.Code} - Sec {s.SectionName} ({s.Semester.Batch})",
                Selected = selectedId.HasValue && s.SectionId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetCourseSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.Courses
            .Where(c => c.IsActive)
            .OrderBy(c => c.CourseCode)
            .Select(c => new SelectListItem
            {
                Value = c.CourseId.ToString(),
                Text = $"{c.CourseCode} - {c.CourseTitle} ({c.Credits} cr)",
                Selected = selectedId.HasValue && c.CourseId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetTeacherSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.Teachers
            .Include(t => t.User)
            .Include(t => t.Department)
            .Where(t => t.Status == "Active")
            .OrderBy(t => t.User.FullName)
            .Select(t => new SelectListItem
            {
                Value = t.TeacherId.ToString(),
                Text = $"{t.User.FullName} ({t.Designation}, {t.Department.Code})",
                Selected = selectedId.HasValue && t.TeacherId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetStudentSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.Students
            .Include(s => s.User)
            .Include(s => s.Section)
            .Where(s => s.Status == "Active")
            .OrderBy(s => s.StudentIdNumber)
            .Select(s => new SelectListItem
            {
                Value = s.StudentId.ToString(),
                Text = $"{s.StudentIdNumber} - {s.User.FullName} (Sec {s.Section.SectionName})",
                Selected = selectedId.HasValue && s.StudentId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetOfferingSelectListAsync(int? selectedId, CancellationToken ct)
    {
        return await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Section)
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Where(co => co.IsActive)
            .OrderBy(co => co.Course.CourseCode)
            .Select(co => new SelectListItem
            {
                Value = co.OfferingId.ToString(),
                Text = $"{co.Course.CourseCode} - Sec {co.Section.SectionName} (Teacher: {co.PrimaryTeacher.User.FullName})",
                Selected = selectedId.HasValue && co.OfferingId == selectedId.Value
            })
            .ToListAsync(ct);
    }

    private async Task<IEnumerable<SelectListItem>> GetStudentUsersSelectListAsync(int sectionId, int? selectedUserId, CancellationToken ct)
    {
        return await _dbContext.Students
            .Include(s => s.User)
            .Where(s => s.SectionId == sectionId && s.Status == "Active")
            .OrderBy(s => s.StudentIdNumber)
            .Select(s => new SelectListItem
            {
                Value = s.UserId.ToString(),
                Text = $"{s.StudentIdNumber} - {s.User.FullName}",
                Selected = selectedUserId.HasValue && s.UserId == selectedUserId.Value
            })
            .ToListAsync(ct);
    }
    #endregion

    #region Reports & Auditing
    [HttpGet]
    public async Task<IActionResult> ReportScheduleUtilization(CancellationToken ct)
    {
        var report = await _reportingService.GetScheduleUtilizationReportAsync(ct);
        return Json(new { success = true, data = report });
    }

    [HttpGet]
    public async Task<IActionResult> ReportRoomUtilization(CancellationToken ct)
    {
        var report = await _reportingService.GetRoomUtilizationReportAsync(ct);
        return Json(new { success = true, data = report });
    }

    [HttpGet]
    public async Task<IActionResult> ReportConfirmationRate(CancellationToken ct)
    {
        var report = await _reportingService.GetTeacherConfirmationRateReportAsync(ct);
        return Json(new { success = true, data = report });
    }

    [HttpGet]
    public async Task<IActionResult> ReportReleasedSlots(CancellationToken ct)
    {
        var report = await _reportingService.GetReleasedSlotsSummaryReportAsync(ct);
        return Json(new { success = true, data = report });
    }

    [HttpGet]
    public async Task<IActionResult> ReportCourseEnrollments(CancellationToken ct)
    {
        var report = await _reportingService.GetCourseEnrollmentSummaryReportAsync(ct);
        return Json(new { success = true, data = report });
    }

    [HttpGet]
    public async Task<IActionResult> ReportSystemSummary(CancellationToken ct)
    {
        var report = await _reportingService.GetSystemSummaryReportAsync(ct);
        return Json(new { success = true, data = report });
    }

    [HttpGet]
    public async Task<IActionResult> PagedAuditLogs([FromQuery] AuditLogFilterDto filter, CancellationToken ct)
    {
        var result = await _auditService.GetAuditLogsPagedAsync(filter, ct);
        return Json(new { success = true, data = result });
    }
    #endregion

    #region Phase 4B JSON APIs for Admin Frontend

    // 1. Dashboard
    [HttpGet("Admin/Api/Dashboard")]
    public async Task<IActionResult> ApiDashboard(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        var model = await _dashboardService.GetAdminDashboardAsync(userId, ct);
        return JsonCamel(new { success = true, data = model });
    }

    // 2. Users Management
    [HttpGet("Admin/Api/Users")]
    public async Task<IActionResult> ApiUsers(CancellationToken ct)
    {
        var users = await _dbContext.Users.AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                userId = u.Id,
                fullName = u.FullName,
                email = u.Email ?? "",
                role = u.Role,
                isActive = u.IsActive,
                initials = u.Initials ?? "CS",
                createdAt = u.CreatedAt
            })
            .ToListAsync(ct);
        return JsonCamel(new { success = true, data = users });
    }

    [HttpPost("Admin/Api/Users/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateUser([FromBody] AdminUserCreateDto model, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Password))
        {
            return JsonCamel(new { success = false, message = "Full name, email, and password are required." }, StatusCodes.Status400BadRequest);
        }

        if (_userManager == null)
        {
            return JsonCamel(new { success = false, message = "User service is unavailable." }, StatusCodes.Status500InternalServerError);
        }

        var existing = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (existing != null)
        {
            return JsonCamel(new { success = false, message = $"An account with email '{model.Email}' already exists." }, StatusCodes.Status409Conflict);
        }

        var role = string.IsNullOrWhiteSpace(model.Role) ? "Student" : model.Role.Trim();
        var allowedRoles = new[] { "Administrator", "Teacher", "Student", "ClassRepresentative" };
        if (!allowedRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
        {
            return JsonCamel(new { success = false, message = "Invalid role specified." }, StatusCodes.Status400BadRequest);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            Role = role,
            Initials = !string.IsNullOrWhiteSpace(model.Initials) ? model.Initials.Trim() : (model.FullName.Length >= 2 ? model.FullName[..2].ToUpperInvariant() : "CS"),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        await _userManager.AddToRoleAsync(user, role);
        if (role == "ClassRepresentative" && !await _userManager.IsInRoleAsync(user, "Student"))
        {
            await _userManager.AddToRoleAsync(user, "Student");
        }

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "User",
            "Account",
            user.Id.ToString(),
            user.Email,
            $"Created user {user.FullName} ({user.Email}) with role {role}",
            ct);

        return JsonCamel(new { success = true, message = $"User '{user.FullName}' registered successfully.", userId = user.Id });
    }

    [HttpPost("Admin/Api/Users/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleUserStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        if (model.Id <= 0) return JsonCamel(new { success = false, message = "Invalid user ID." }, StatusCodes.Status400BadRequest);
        if (model.Id == _currentUserService.UserId)
        {
            return JsonCamel(new { success = false, message = "You cannot deactivate your own administrative account." }, StatusCodes.Status400BadRequest);
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == model.Id, ct);
        if (user == null) return JsonCamel(new { success = false, message = "User not found." }, StatusCodes.Status404NotFound);

        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        if (!user.IsActive && _userManager != null)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "ToggleStatus",
            "User",
            "Account",
            user.Id.ToString(),
            user.Email ?? user.FullName,
            $"Toggled status of user {user.FullName} to {(user.IsActive ? "Active" : "Inactive")}",
            ct);

        return JsonCamel(new { success = true, message = $"User is now {(user.IsActive ? "Active" : "Inactive")}.", isActive = user.IsActive });
    }

    // 3. Teachers
    [HttpGet("Admin/Api/Teachers")]
    public async Task<IActionResult> ApiTeachers(int? departmentId, CancellationToken ct)
    {
        var teachers = await _academicService.GetTeachersAsync(departmentId, ct);
        return JsonCamel(new { success = true, data = teachers });
    }

    [HttpPost("Admin/Api/Teachers/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateTeacher([FromBody] TeacherCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateTeacherAsync(model, ct);
        if (!success)
        {
            return JsonCamel(new { success = false, message = error ?? "Failed to create teacher account." }, StatusCodes.Status400BadRequest);
        }

        return JsonCamel(new { success = true, message = $"Teacher '{model.FullName}' registered successfully." });
    }

    [HttpPost("Admin/Api/Teachers/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateTeacher([FromBody] TeacherEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateTeacherAsync(model, ct);
        if (!success)
        {
            return JsonCamel(new { success = false, message = error ?? "Failed to update teacher." }, StatusCodes.Status400BadRequest);
        }

        return JsonCamel(new { success = true, message = $"Teacher '{model.FullName}' updated." });
    }

    [HttpPost("Admin/Api/Teachers/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleTeacherStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleTeacherStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Teacher status toggled." });
    }

    // 4. Students
    [HttpGet("Admin/Api/Students")]
    public async Task<IActionResult> ApiStudents(int? sectionId, int? departmentId, CancellationToken ct)
    {
        var students = await _academicService.GetStudentsAsync(sectionId, departmentId, ct);
        return JsonCamel(new { success = true, data = students });
    }

    [HttpPost("Admin/Api/Students/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateStudent([FromBody] StudentCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateStudentAsync(model, ct);
        if (!success)
        {
            return JsonCamel(new { success = false, message = error ?? "Failed to create student account." }, StatusCodes.Status400BadRequest);
        }

        return JsonCamel(new { success = true, message = $"Student '{model.FullName}' registered successfully." });
    }

    [HttpPost("Admin/Api/Students/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateStudent([FromBody] StudentEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateStudentAsync(model, ct);
        if (!success)
        {
            return JsonCamel(new { success = false, message = error ?? "Failed to update student." }, StatusCodes.Status400BadRequest);
        }

        return JsonCamel(new { success = true, message = $"Student '{model.FullName}' updated." });
    }

    [HttpPost("Admin/Api/Students/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleStudentStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleStudentStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Student status toggled." });
    }

    // 5. Departments
    [HttpGet("Admin/Api/Departments")]
    public async Task<IActionResult> ApiDepartments(CancellationToken ct)
    {
        var depts = await _academicService.GetDepartmentsAsync(ct);
        return JsonCamel(new { success = true, data = depts });
    }

    [HttpPost("Admin/Api/Departments/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateDepartment([FromBody] DepartmentCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateDepartmentAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to create department." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Department '{model.Code}' created successfully." });
    }

    [HttpPost("Admin/Api/Departments/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateDepartment([FromBody] DepartmentCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateDepartmentAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to update department." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Department '{model.Code}' updated successfully." });
    }

    [HttpPost("Admin/Api/Departments/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleDepartmentStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleDepartmentStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Department status toggled." });
    }

    // 6. Semesters
    [HttpGet("Admin/Api/Semesters")]
    public async Task<IActionResult> ApiSemesters(CancellationToken ct)
    {
        var semesters = await _academicService.GetSemestersAsync(ct);
        return JsonCamel(new { success = true, data = semesters });
    }

    [HttpPost("Admin/Api/Semesters/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateSemester([FromBody] SemesterCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateSemesterAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to create semester." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Semester '{model.Title}' ({model.Batch}) created." });
    }

    [HttpPost("Admin/Api/Semesters/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateSemester([FromBody] SemesterCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateSemesterAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to update semester." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Semester '{model.Title}' updated." });
    }

    [HttpPost("Admin/Api/Semesters/Activate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiActivateSemester([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ActivateSemesterAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Semester marked active for scheduling (BR-14)." });
    }

    // 7. Courses
    [HttpGet("Admin/Api/Courses")]
    public async Task<IActionResult> ApiCourses(int? departmentId, CancellationToken ct)
    {
        var courses = await _academicService.GetCoursesAsync(departmentId, ct);
        return JsonCamel(new { success = true, data = courses });
    }

    [HttpPost("Admin/Api/Courses/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateCourse([FromBody] CourseCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateCourseAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to create course." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Course '{model.CourseCode}' created successfully." });
    }

    [HttpPost("Admin/Api/Courses/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateCourse([FromBody] CourseCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateCourseAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to update course." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Course '{model.CourseCode}' updated." });
    }

    [HttpPost("Admin/Api/Courses/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleCourseStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleCourseStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Course status toggled." });
    }

    // 8. Sections
    [HttpGet("Admin/Api/Sections")]
    public async Task<IActionResult> ApiSections(int? departmentId, int? semesterId, CancellationToken ct)
    {
        var sections = await _academicService.GetSectionsAsync(departmentId, semesterId, ct);
        return JsonCamel(new { success = true, data = sections });
    }

    [HttpPost("Admin/Api/Sections/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateSection([FromBody] SectionCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateSectionAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to create section." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Section '{model.SectionName}' created successfully." });
    }

    [HttpPost("Admin/Api/Sections/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateSection([FromBody] SectionCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateSectionAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to update section." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Section '{model.SectionName}' updated." });
    }

    [HttpPost("Admin/Api/Sections/AssignCR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiAssignCR([FromBody] AdminAssignCrDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.AssignClassRepresentativeAsync(model.SectionId, model.StudentUserId, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Class Representative assignment updated (BR-08)." });
    }

    [HttpPost("Admin/Api/Sections/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleSectionStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleSectionStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Section status toggled." });
    }

    // 9. Rooms & Laboratories
    [HttpGet("Admin/Api/Rooms")]
    public async Task<IActionResult> ApiRooms(string? type, CancellationToken ct)
    {
        var rooms = await _academicService.GetRoomsAsync(type, ct);
        return JsonCamel(new { success = true, data = rooms });
    }

    [HttpPost("Admin/Api/Rooms/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateRoom([FromBody] RoomCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateRoomAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to create room." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Room '{model.RoomNumber}' ({model.Type}) registered successfully." });
    }

    [HttpPost("Admin/Api/Rooms/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateRoom([FromBody] RoomCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateRoomAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to update room." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = $"Room '{model.RoomNumber}' updated." });
    }

    [HttpPost("Admin/Api/Rooms/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleRoomStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleRoomStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Room status toggled." });
    }

    // 10. Teacher Assignments (CourseOfferings)
    [HttpGet("Admin/Api/Offerings")]
    public async Task<IActionResult> ApiOfferings(int? semesterId, int? departmentId, int? sectionId, CancellationToken ct)
    {
        var offerings = await _academicService.GetCourseOfferingsAsync(semesterId, departmentId, sectionId, ct);
        return JsonCamel(new { success = true, data = offerings });
    }

    [HttpPost("Admin/Api/Offerings/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateOffering([FromBody] CourseOfferingCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.CreateCourseOfferingAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to create course offering." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Teacher assigned to course offering successfully." });
    }

    [HttpPost("Admin/Api/Offerings/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateOffering([FromBody] CourseOfferingCreateEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return JsonCamel(new { success = false, message = errors }, StatusCodes.Status400BadRequest);
        }

        var (success, error) = await _academicService.UpdateCourseOfferingAsync(model, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to update offering." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Teacher assignment updated." });
    }

    [HttpPost("Admin/Api/Offerings/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiToggleOfferingStatus([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.ToggleCourseOfferingStatusAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Offering status toggled." });
    }

    // 11. Enrollments
    [HttpGet("Admin/Api/Enrollments")]
    public async Task<IActionResult> ApiEnrollments(int? offeringId, int? studentId, CancellationToken ct)
    {
        if (offeringId.HasValue)
        {
            var byOffering = await _academicService.GetEnrollmentsByOfferingAsync(offeringId.Value, ct);
            return JsonCamel(new { success = true, data = byOffering });
        }
        if (studentId.HasValue)
        {
            var byStudent = await _academicService.GetEnrollmentsByStudentAsync(studentId.Value, ct);
            return JsonCamel(new { success = true, data = byStudent });
        }

        var enrollments = await _dbContext.CourseEnrollments.AsNoTracking()
            .Include(ce => ce.Student).ThenInclude(s => s.User)
            .Include(ce => ce.CourseOffering).ThenInclude(co => co.Course)
            .Include(ce => ce.CourseOffering).ThenInclude(co => co.Section)
            .OrderByDescending(ce => ce.EnrolledAt)
            .Take(100)
            .Select(ce => new
            {
                enrollmentId = ce.EnrollmentId,
                studentId = ce.StudentId,
                studentIdNumber = ce.Student.StudentIdNumber,
                studentName = ce.Student.User.FullName,
                offeringId = ce.OfferingId,
                courseCode = ce.CourseOffering.Course.CourseCode,
                courseTitle = ce.CourseOffering.Course.CourseTitle,
                sectionName = ce.CourseOffering.Section.SectionName,
                enrolledAt = ce.EnrolledAt,
                status = ce.Status
            })
            .ToListAsync(ct);

        return JsonCamel(new { success = true, data = enrollments });
    }

    [HttpPost("Admin/Api/Enrollments/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateEnrollment([FromBody] AdminEnrollmentCreateDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.EnrollStudentAsync(model.OfferingId, model.StudentId, ct);
        if (!success) return JsonCamel(new { success = false, message = error ?? "Failed to enroll student." }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Student enrolled successfully (BR-09)." });
    }

    [HttpPost("Admin/Api/Enrollments/Drop")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiDropEnrollment([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var (success, error) = await _academicService.DropEnrollmentAsync(model.Id, ct);
        if (!success) return JsonCamel(new { success = false, message = error }, StatusCodes.Status400BadRequest);
        return JsonCamel(new { success = true, message = "Enrollment removed." });
    }

    // 12. Master Schedules
    [HttpGet("Admin/Api/Schedules")]
    public async Task<IActionResult> ApiSchedules(int? offeringId, int? roomId, int? teacherId, byte? dayOfWeek, CancellationToken ct)
    {
        var query = _dbContext.ClassSchedules.AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Room)
            .Include(cs => cs.Teacher).ThenInclude(t => t.User)
            .AsQueryable();

        if (offeringId.HasValue) query = query.Where(cs => cs.OfferingId == offeringId.Value);
        if (roomId.HasValue) query = query.Where(cs => cs.RoomId == roomId.Value);
        if (teacherId.HasValue) query = query.Where(cs => cs.TeacherId == teacherId.Value);
        if (dayOfWeek.HasValue) query = query.Where(cs => cs.DayOfWeek == dayOfWeek.Value);

        var schedules = await query
            .OrderBy(cs => cs.DayOfWeek)
            .ThenBy(cs => cs.SlotNumber)
            .Select(cs => new
            {
                scheduleId = cs.ScheduleId,
                dayOfWeek = cs.DayOfWeek,
                dayName = cs.DayName,
                slotNumber = cs.SlotNumber,
                startTime = cs.TimeSlot.StartTime.ToString(@"hh\:mm"),
                endTime = cs.TimeSlot.EndTime.ToString(@"hh\:mm"),
                timeSlotName = cs.TimeSlot.Label,
                offeringId = cs.OfferingId,
                courseId = cs.CourseOffering.CourseId,
                courseCode = cs.CourseOffering.Course.CourseCode,
                courseTitle = cs.CourseOffering.Course.CourseTitle,
                sectionId = cs.CourseOffering.SectionId,
                sectionName = cs.CourseOffering.Section.SectionName,
                roomId = cs.RoomId,
                roomNumber = cs.Room.RoomNumber,
                building = cs.Room.Building,
                teacherId = cs.TeacherId,
                teacherName = cs.Teacher.User.FullName,
                isVerified = cs.IsVerified,
                notes = cs.Notes,
                status = "Scheduled"
            })
            .ToListAsync(ct);

        return JsonCamel(new { success = true, data = schedules });
    }

    [HttpPost("Admin/Api/Schedules/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateSchedule([FromBody] AdminScheduleCreateDto model, CancellationToken ct)
    {
        if (model.OfferingId <= 0 || model.RoomId <= 0 || model.TeacherId <= 0 || model.SlotNumber <= 0)
        {
            return JsonCamel(new { success = false, message = "Course offering, room, teacher, and slot are required." }, StatusCodes.Status400BadRequest);
        }

        if (model.DayOfWeek < 1 || model.DayOfWeek > 7)
        {
            return JsonCamel(new { success = false, message = "DayOfWeek must be between 1 (Sunday) and 7 (Saturday)." }, StatusCodes.Status400BadRequest);
        }

        var timeSlot = await _dbContext.TimeSlots.AsNoTracking().FirstOrDefaultAsync(ts => ts.SlotNumber == model.SlotNumber, ct);
        if (timeSlot == null || timeSlot.EndTime <= timeSlot.StartTime)
        {
            return JsonCamel(new { success = false, message = "Selected time slot does not exist or has an invalid time range." }, StatusCodes.Status400BadRequest);
        }

        var offering = await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Section)
            .Include(co => co.Semester)
            .FirstOrDefaultAsync(co => co.OfferingId == model.OfferingId, ct);
        if (offering == null) return JsonCamel(new { success = false, message = "Course offering does not exist." }, StatusCodes.Status400BadRequest);
        if (!offering.IsActive || offering.Semester?.IsActive != true)
        {
            return JsonCamel(new { success = false, message = "Scheduling is blocked for inactive course offerings or inactive semesters (BR-14)." }, StatusCodes.Status400BadRequest);
        }

        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomId == model.RoomId, ct);
        if (room == null || !room.IsAvailable) return JsonCamel(new { success = false, message = "Selected room is not available." }, StatusCodes.Status400BadRequest);

        var teacher = await _dbContext.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.TeacherId == model.TeacherId, ct);
        if (teacher == null || teacher.Status != "Active") return JsonCamel(new { success = false, message = "Teacher does not exist or is inactive." }, StatusCodes.Status400BadRequest);

        var canonicalDayName = ResolveDayName(model.DayOfWeek);

        // Conflict check 1: Room conflict on the same day and slot
        var roomConflict = await _dbContext.ClassSchedules.AnyAsync(s => s.DayOfWeek == model.DayOfWeek && s.SlotNumber == model.SlotNumber && s.RoomId == model.RoomId, ct);
        if (roomConflict)
        {
            return JsonCamel(new { success = false, message = $"Room conflict: Room '{room.RoomNumber}' is already scheduled for another class at slot {model.SlotNumber} on {canonicalDayName}." }, StatusCodes.Status409Conflict);
        }

        // Conflict check 2: Teacher conflict on the same day and slot
        var teacherConflict = await _dbContext.ClassSchedules.AnyAsync(s =>
            s.DayOfWeek == model.DayOfWeek && s.SlotNumber == model.SlotNumber &&
            (s.TeacherId == model.TeacherId || s.SecondaryTeacherId == model.TeacherId) &&
            s.CourseOffering.IsActive && s.CourseOffering.Semester.IsActive, ct);
        if (teacherConflict)
        {
            return JsonCamel(new { success = false, message = $"Teacher conflict: {teacher.User.FullName} is already scheduled for another class at slot {model.SlotNumber} on {canonicalDayName}." }, StatusCodes.Status409Conflict);
        }

        // Conflict check 3: Section conflict on the same day and slot
        var sectionConflict = await _dbContext.ClassSchedules.AnyAsync(s =>
            s.DayOfWeek == model.DayOfWeek && s.SlotNumber == model.SlotNumber &&
            s.CourseOffering.SectionId == offering.SectionId &&
            s.CourseOffering.IsActive && s.CourseOffering.Semester.IsActive, ct);
        if (sectionConflict)
        {
            return JsonCamel(new { success = false, message = $"Section conflict: Section {offering.Section.SectionName} already has a scheduled class at slot {model.SlotNumber} on {canonicalDayName}." }, StatusCodes.Status409Conflict);
        }

        var schedule = new ClassSchedule
        {
            OfferingId = model.OfferingId,
            RoomId = model.RoomId,
            TeacherId = model.TeacherId,
            DayOfWeek = model.DayOfWeek,
            DayName = canonicalDayName,
            SlotNumber = model.SlotNumber,
            Notes = model.Notes?.Trim(),
            IsVerified = true,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.ClassSchedules.Add(schedule);
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "Schedule",
            "ClassSchedule",
            schedule.ScheduleId.ToString(),
            $"{offering.Course.CourseCode} - Room {room.RoomNumber}",
            $"Created class schedule for {offering.Course.CourseCode} (Sec {offering.Section.SectionName}) in Room {room.RoomNumber} on {schedule.DayName} slot {schedule.SlotNumber}",
            ct);

        await NotifyScheduleChangeAsync(schedule, offering, room, teacher, "New Class Scheduled", "added to", ct);

        return JsonCamel(new { success = true, message = "Class schedule created successfully.", scheduleId = schedule.ScheduleId });
    }

    [HttpPost("Admin/Api/Schedules/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiUpdateSchedule([FromBody] AdminScheduleUpdateDto model, CancellationToken ct)
    {
        if (model.ScheduleId <= 0 || model.OfferingId <= 0 || model.RoomId <= 0 || model.TeacherId <= 0 || model.SlotNumber <= 0)
        {
            return JsonCamel(new { success = false, message = "Schedule ID, course offering, room, teacher, and slot are required." }, StatusCodes.Status400BadRequest);
        }

        if (model.DayOfWeek < 1 || model.DayOfWeek > 7)
        {
            return JsonCamel(new { success = false, message = "DayOfWeek must be between 1 (Sunday) and 7 (Saturday)." }, StatusCodes.Status400BadRequest);
        }

        var timeSlot = await _dbContext.TimeSlots.AsNoTracking().FirstOrDefaultAsync(ts => ts.SlotNumber == model.SlotNumber, ct);
        if (timeSlot == null || timeSlot.EndTime <= timeSlot.StartTime)
        {
            return JsonCamel(new { success = false, message = "Selected time slot does not exist or has an invalid time range." }, StatusCodes.Status400BadRequest);
        }

        var schedule = await _dbContext.ClassSchedules
            .Include(s => s.CourseOffering).ThenInclude(co => co.Course)
            .Include(s => s.CourseOffering).ThenInclude(co => co.Section)
            .Include(s => s.Room)
            .Include(s => s.Teacher).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(s => s.ScheduleId == model.ScheduleId, ct);

        if (schedule == null)
        {
            return JsonCamel(new { success = false, message = "Class schedule not found." }, StatusCodes.Status404NotFound);
        }

        var offering = await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Section)
            .Include(co => co.Semester)
            .FirstOrDefaultAsync(co => co.OfferingId == model.OfferingId, ct);
        if (offering == null) return JsonCamel(new { success = false, message = "Course offering does not exist." }, StatusCodes.Status400BadRequest);
        if (!offering.IsActive || offering.Semester?.IsActive != true)
        {
            return JsonCamel(new { success = false, message = "Scheduling is blocked for inactive course offerings or inactive semesters (BR-14)." }, StatusCodes.Status400BadRequest);
        }

        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomId == model.RoomId, ct);
        if (room == null || !room.IsAvailable) return JsonCamel(new { success = false, message = "Selected room is not available." }, StatusCodes.Status400BadRequest);

        var teacher = await _dbContext.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.TeacherId == model.TeacherId, ct);
        if (teacher == null || teacher.Status != "Active") return JsonCamel(new { success = false, message = "Teacher does not exist or is inactive." }, StatusCodes.Status400BadRequest);

        var canonicalDayName = ResolveDayName(model.DayOfWeek);

        // Conflict check 1: Room conflict on the same day and slot (excluding current schedule)
        var roomConflict = await _dbContext.ClassSchedules.AnyAsync(s => s.ScheduleId != model.ScheduleId && s.DayOfWeek == model.DayOfWeek && s.SlotNumber == model.SlotNumber && s.RoomId == model.RoomId, ct);
        if (roomConflict)
        {
            return JsonCamel(new { success = false, message = $"Room conflict: Room '{room.RoomNumber}' is already scheduled for another class at slot {model.SlotNumber} on {canonicalDayName}." }, StatusCodes.Status409Conflict);
        }

        // Conflict check 2: Teacher conflict on the same day and slot (excluding current schedule)
        var teacherConflict = await _dbContext.ClassSchedules.AnyAsync(s =>
            s.ScheduleId != model.ScheduleId && s.DayOfWeek == model.DayOfWeek && s.SlotNumber == model.SlotNumber &&
            (s.TeacherId == model.TeacherId || s.SecondaryTeacherId == model.TeacherId) &&
            s.CourseOffering.IsActive && s.CourseOffering.Semester.IsActive, ct);
        if (teacherConflict)
        {
            return JsonCamel(new { success = false, message = $"Teacher conflict: {teacher.User.FullName} is already scheduled for another class at slot {model.SlotNumber} on {canonicalDayName}." }, StatusCodes.Status409Conflict);
        }

        // Conflict check 3: Section conflict on the same day and slot (excluding current schedule)
        var sectionConflict = await _dbContext.ClassSchedules.AnyAsync(s =>
            s.ScheduleId != model.ScheduleId && s.DayOfWeek == model.DayOfWeek && s.SlotNumber == model.SlotNumber &&
            s.CourseOffering.SectionId == offering.SectionId &&
            s.CourseOffering.IsActive && s.CourseOffering.Semester.IsActive, ct);
        if (sectionConflict)
        {
            return JsonCamel(new { success = false, message = $"Section conflict: Section {offering.Section.SectionName} already has a scheduled class at slot {model.SlotNumber} on {canonicalDayName}." }, StatusCodes.Status409Conflict);
        }

        schedule.OfferingId = model.OfferingId;
        schedule.RoomId = model.RoomId;
        schedule.TeacherId = model.TeacherId;
        schedule.DayOfWeek = model.DayOfWeek;
        schedule.DayName = canonicalDayName;
        schedule.SlotNumber = model.SlotNumber;
        schedule.Notes = model.Notes?.Trim();

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Schedule",
            "ClassSchedule",
            schedule.ScheduleId.ToString(),
            $"{offering.Course.CourseCode} - Room {room.RoomNumber}",
            $"Updated class schedule for {offering.Course.CourseCode} (Sec {offering.Section.SectionName}) in Room {room.RoomNumber} on {schedule.DayName} slot {schedule.SlotNumber}",
            ct);

        await NotifyScheduleChangeAsync(schedule, offering, room, teacher, "Class Schedule Updated", "updated in", ct);

        return JsonCamel(new { success = true, message = "Class schedule updated successfully." });
    }

    private static string ResolveDayName(byte dayOfWeek) => dayOfWeek switch
    {
        1 => "Sunday",
        2 => "Monday",
        3 => "Tuesday",
        4 => "Wednesday",
        5 => "Thursday",
        6 => "Friday",
        7 => "Saturday",
        _ => "Sunday"
    };

    private async Task NotifyScheduleChangeAsync(
        ClassSchedule schedule,
        CourseOffering offering,
        Room room,
        Teacher teacher,
        string title,
        string verb,
        CancellationToken ct)
    {
        if (_notificationService == null) return;

        var summary = $"{offering.Course.CourseCode} (Section {offering.Section.SectionName}) was {verb} {schedule.DayName} Slot {schedule.SlotNumber} in {room.RoomNumber}.";
        await _notificationService.CreateNotificationAsync(
            teacher.UserId,
            title,
            summary,
            "info",
            "Schedule",
            "ClassSchedule",
            schedule.ScheduleId.ToString(),
            ct);

        var studentUserIds = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Where(ce => ce.OfferingId == offering.OfferingId && ce.Status == "Enrolled")
            .Select(ce => ce.Student.UserId)
            .Distinct()
            .ToListAsync(ct);

        if (studentUserIds.Count > 0)
        {
            await _notificationService.CreateBulkNotificationsAsync(
                studentUserIds,
                title,
                summary,
                "info",
                "Schedule",
                "ClassSchedule",
                schedule.ScheduleId.ToString(),
                ct);
        }
    }

    // 13. Reservations
    [HttpGet("Admin/Api/Reservations")]
    public async Task<IActionResult> ApiReservations(CancellationToken ct)
    {
        var reservations = await _dbContext.SlotReservations.AsNoTracking()
            .Include(r => r.TimeSlot)
            .Include(r => r.Room)
            .Include(r => r.ReservingTeacher).ThenInclude(t => t.User)
            .Include(r => r.TargetOffering).ThenInclude(co => co.Course)
            .OrderByDescending(r => r.ClassDate).ThenBy(r => r.SlotNumber)
            .Select(r => new
            {
                reservationId = r.ReservationId,
                classDate = r.ClassDate.ToString("yyyy-MM-dd"),
                slotNumber = r.SlotNumber,
                startTime = r.TimeSlot.StartTime.ToString(@"hh\:mm"),
                endTime = r.TimeSlot.EndTime.ToString(@"hh\:mm"),
                roomId = r.RoomId,
                roomNumber = r.Room.RoomNumber,
                building = r.Room.Building,
                reservingTeacherId = r.ReservingTeacherId,
                teacherName = r.ReservingTeacher.User.FullName,
                courseCode = r.TargetOffering.Course.CourseCode,
                courseTitle = r.TargetOffering.Course.CourseTitle,
                purpose = r.Purpose,
                reservationStatus = r.ReservationStatus,
                reservedAt = r.ReservedAt
            })
            .ToListAsync(ct);

        return JsonCamel(new { success = true, data = reservations });
    }

    // 14. Notices
    [HttpGet("Admin/Api/Notices")]
    public async Task<IActionResult> ApiNotices(CancellationToken ct)
    {
        var notices = await _dbContext.Notices.AsNoTracking()
            .Include(n => n.AuthorUser)
            .Include(n => n.Section)
            .Include(n => n.Department)
            .Include(n => n.Semester)
            .OrderByDescending(n => n.PublishedAt)
            .Select(n => new
            {
                noticeId = n.NoticeId,
                title = n.Title,
                content = n.Body,
                body = n.Body,
                category = "General",
                scope = n.AudienceScope,
                audienceScope = n.AudienceScope,
                priority = "Normal",
                authorName = n.AuthorUser.FullName,
                authorRole = n.AuthorRole,
                targetSectionId = n.SectionId,
                targetSectionName = n.Section != null ? n.Section.SectionName : null,
                targetDepartmentId = n.DepartmentId,
                targetDepartmentCode = n.Department != null ? n.Department.Code : null,
                targetDepartmentName = n.Department != null ? n.Department.Name : null,
                targetSemesterId = n.SemesterId,
                targetSemesterBatch = n.Semester != null ? n.Semester.Batch : null,
                createdAt = n.PublishedAt,
                createdAtFormatted = n.PublishedAt.ToString("MMM dd, yyyy"),
                isActive = n.IsActive
            })
            .ToListAsync(ct);

        return JsonCamel(new { success = true, data = notices });
    }

    [HttpPost("Admin/Api/Notices/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiCreateNotice([FromBody] CreateNoticeRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized(new { success = false, message = "User not authenticated." });

        if (_noticeService == null) return JsonCamel(new { success = false, message = "Notice service unavailable." }, StatusCodes.Status500InternalServerError);

        var result = await _noticeService.CreateNoticeAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            return JsonCamel(new { success = false, message = result.Message }, StatusCodes.Status400BadRequest);
        }

        return JsonCamel(new { success = true, message = result.Message, notice = result.Notice });
    }

    [HttpPost("Admin/Api/Notices/Deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApiDeactivateNotice([FromBody] AdminIdDto model, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized(new { success = false, message = "User not authenticated." });

        if (_noticeService == null) return JsonCamel(new { success = false, message = "Notice service unavailable." }, StatusCodes.Status500InternalServerError);

        var result = await _noticeService.DeactivateNoticeAsync(model.Id, userId.Value, ct);
        if (!result.Success)
        {
            return JsonCamel(new { success = false, message = result.Message }, StatusCodes.Status400BadRequest);
        }

        return JsonCamel(new { success = true, message = result.Message });
    }

    // 15. Audit Logs
    [HttpGet("Admin/Api/AuditLogs")]
    public async Task<IActionResult> ApiAuditLogs(CancellationToken ct)
    {
        var logs = await _dbContext.AuditLogs.AsNoTracking()
            .Include(a => a.ActorUser)
            .OrderByDescending(a => a.Timestamp)
            .Take(150)
            .Select(a => new
            {
                auditId = a.AuditLogId,
                action = a.Action,
                actor = a.ActorName,
                role = a.ActorRole,
                target = a.Target,
                targetType = a.EntityType,
                details = a.Details,
                category = a.Category,
                time = a.Timestamp.ToString("MMM dd, yyyy HH:mm"),
                timestamp = a.Timestamp
            })
            .ToListAsync(ct);

        return JsonCamel(new { success = true, data = logs });
    }

    #endregion
}

