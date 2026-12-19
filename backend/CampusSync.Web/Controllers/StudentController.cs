using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

public class StudentProfileUpdateDto
{
    public string? PhoneNumber { get; set; }
}

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUserService;
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly IAuditService _auditService;
    private readonly ICampusCalendarService _calendarService;

    private static readonly JsonSerializerOptions CamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private ContentResult JsonCamel<T>(T data, int statusCode = StatusCodes.Status200OK)
    {
        var json = JsonSerializer.Serialize(data, CamelCaseJsonOptions);
        return new ContentResult
        {
            Content = json,
            ContentType = "application/json",
            StatusCode = statusCode
        };
    }

    public StudentController(
        IDashboardService dashboardService,
        ICurrentUserService currentUserService,
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        IAuditService auditService,
        ICampusCalendarService calendarService)
    {
        _dashboardService = dashboardService;
        _currentUserService = currentUserService;
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _auditService = auditService;
        _calendarService = calendarService;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        var model = await _dashboardService.GetStudentDashboardAsync(userId, ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DashboardData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var model = await _dashboardService.GetStudentDashboardAsync(userId.Value, ct);
        return JsonCamel(new { success = true, data = model });
    }

    [HttpGet]
    public async Task<IActionResult> Timetable([FromQuery] string? day, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        // 1. Locate student or CR profile
        var student = await _dbContext.Students
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .Include(s => s.Section)
            .Include(s => s.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId.Value, ct);

        int? sectionId = student?.SectionId;
        string sectionName = student?.Section?.SectionName ?? "A";
        string batch = student?.Semester?.Batch ?? "10th";
        byte semesterNumber = student?.Semester?.SemesterNumber ?? 4;
        string departmentName = student?.Department?.Name ?? "Computer Science & Engineering";

        if (!sectionId.HasValue)
        {
            // Fallback for CR user
            var crSection = await _dbContext.Sections
                .Include(s => s.Department)
                .Include(s => s.Semester)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.ClassRepresentativeUserId == userId.Value && s.IsActive, ct);

            if (crSection != null)
            {
                sectionId = crSection.SectionId;
                sectionName = crSection.SectionName;
                batch = crSection.Semester?.Batch ?? "10th";
                semesterNumber = crSection.Semester?.SemesterNumber ?? 4;
                departmentName = crSection.Department?.Name ?? "Computer Science & Engineering";
            }
        }

        if (!sectionId.HasValue)
        {
            return Forbid();
        }

        // 2. Fetch verified routine schedule for student's section
        var schedules = await _dbContext.ClassSchedules
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Where(cs => cs.CourseOffering.SectionId == sectionId.Value &&
                         cs.IsVerified &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .AsNoTracking()
            .ToListAsync(ct);

        // Calculate occurrence date for each recurring weekday
        var campusToday = _calendarService.GetCampusToday();
        var daysOfWeek = _calendarService.TeachingDays;
        var occurrenceDatesByDow = new Dictionary<DayOfWeek, DateOnly>();

        foreach (var dow in daysOfWeek)
        {
            var diff = ((int)dow - (int)campusToday.DayOfWeek + 7) % 7;
            var occDate = campusToday.AddDays(diff);
            occurrenceDatesByDow[dow] = occDate;
        }

        var relevantDates = occurrenceDatesByDow.Values.Distinct().ToList();
        var scheduleIds = schedules.Select(s => s.ScheduleId).ToList();

        // 3. Fetch confirmations specifically matching scheduleIds and the relevant occurrence dates
        var confirmations = await _dbContext.ClassConfirmations
            .Where(c => scheduleIds.Contains(c.ScheduleId) && relevantDates.Contains(c.ClassDate))
            .AsNoTracking()
            .ToListAsync(ct);

        // 4. Fetch valid, upcoming makeup/extra reservations for this section (ClassDate >= campusToday)
        var reservations = await _dbContext.SlotReservations
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.Room)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
            .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
            .Where(sr => sr.TargetOffering.SectionId == sectionId.Value &&
                        sr.TargetOffering.IsActive &&
                        sr.TargetOffering.Semester.IsActive &&
                        sr.ClassDate >= campusToday &&
                        (sr.ReservationStatus == "Reserved" || sr.ReservationStatus == "Confirmed"))
            .OrderBy(sr => sr.ClassDate)
            .ThenBy(sr => sr.SlotNumber)
            .AsNoTracking()
            .ToListAsync(ct);

        var entries = new List<StudentTimetableEntryDto>();

        foreach (var cs in schedules)
        {
            var dayOfWeekEnum = cs.DayOfWeek switch
            {
                1 => DayOfWeek.Sunday,
                2 => DayOfWeek.Monday,
                3 => DayOfWeek.Tuesday,
                4 => DayOfWeek.Wednesday,
                5 => DayOfWeek.Thursday,
                6 => DayOfWeek.Friday,
                7 => DayOfWeek.Saturday,
                _ => DayOfWeek.Sunday
            };

            DateOnly? occDate = occurrenceDatesByDow.TryGetValue(dayOfWeekEnum, out var dVal) ? dVal : null;
            var conf = occDate.HasValue
                ? confirmations.FirstOrDefault(c => c.ScheduleId == cs.ScheduleId && c.ClassDate == occDate.Value)
                : null;

            var isDeclined = conf != null && (conf.ConfirmationStatus == "Declined" || conf.ConfirmationStatus == "AutoReleased");
            var isPending = conf == null || conf.ConfirmationStatus == "Pending";
            var status = isDeclined ? (conf?.ConfirmationStatus ?? "Declined") : (isPending ? "Pending" : "Confirmed");

            var timeStr = cs.TimeSlot != null
                ? $"{cs.TimeSlot.StartTime:hh\\:mm} - {cs.TimeSlot.EndTime:hh\\:mm}"
                : "09:00 - 09:40";

            entries.Add(new StudentTimetableEntryDto
            {
                Id = cs.ScheduleId,
                ScheduleId = cs.ScheduleId,
                ReservationId = null,
                ClassDate = occDate,
                DateLabel = occDate.HasValue ? occDate.Value.ToString("yyyy-MM-dd") : string.Empty,
                Day = cs.DayName?.Trim() ?? string.Empty,
                SlotNumber = cs.SlotNumber,
                Period = $"Period {cs.SlotNumber}",
                Time = timeStr,
                CourseId = cs.CourseOffering?.Course?.CourseCode ?? string.Empty,
                CourseCode = cs.CourseOffering?.Course?.CourseCode ?? string.Empty,
                CourseName = cs.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                Course = cs.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                Room = cs.Room != null ? $"{cs.Room.Building} - {cs.Room.RoomNumber}" : "TBD",
                Teacher = cs.CourseOffering?.PrimaryTeacher?.User?.FullName ?? "Faculty",
                Section = sectionName,
                Status = status,
                IsReleased = isDeclined,
                IsExtra = false
            });
        }

        var upcomingMakeupSessions = new List<StudentTimetableEntryDto>();

        foreach (var r in reservations)
        {
            var dayName = r.ClassDate.DayOfWeek.ToString();
            var timeStr = r.TimeSlot != null
                ? $"{r.TimeSlot.StartTime:hh\\:mm} - {r.TimeSlot.EndTime:hh\\:mm}"
                : "09:00 - 09:40";

            var makeupDto = new StudentTimetableEntryDto
            {
                Id = -r.ReservationId,
                ScheduleId = r.OriginalScheduleId,
                ReservationId = r.ReservationId,
                ClassDate = r.ClassDate,
                DateLabel = r.ClassDate.ToString("yyyy-MM-dd"),
                Day = dayName,
                SlotNumber = r.SlotNumber,
                Period = $"Period {r.SlotNumber}",
                Time = timeStr,
                CourseId = r.TargetOffering?.Course?.CourseCode ?? string.Empty,
                CourseCode = r.TargetOffering?.Course?.CourseCode ?? string.Empty,
                CourseName = r.TargetOffering?.Course?.CourseTitle ?? string.Empty,
                Course = r.TargetOffering?.Course?.CourseTitle ?? string.Empty,
                Room = r.Room != null ? $"{r.Room.Building} - {r.Room.RoomNumber}" : "TBD",
                Teacher = r.ReservingTeacher?.User?.FullName ?? "Faculty",
                Section = sectionName,
                Status = "Extra / Makeup",
                IsReleased = false,
                IsExtra = true
            };

            upcomingMakeupSessions.Add(makeupDto);
        }

        var activeCount = entries.Count(e => !e.IsReleased && !e.IsExtra);
        var releasedCount = entries.Count(e => e.IsReleased);
        var extraCount = upcomingMakeupSessions.Count;

        var filteredRecurring = entries;
        var filteredMakeup = upcomingMakeupSessions;

        if (!string.IsNullOrWhiteSpace(day) && !day.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var filterDay = day.Trim();
            filteredRecurring = entries.Where(e => e.Day.Equals(filterDay, StringComparison.OrdinalIgnoreCase)).ToList();
            filteredMakeup = upcomingMakeupSessions.Where(e => e.Day.Equals(filterDay, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return JsonCamel(new
        {
            success = true,
            data = filteredRecurring,
            upcomingMakeupSessions = filteredMakeup,
            studentInfo = new
            {
                studentIdNumber = student?.StudentIdNumber ?? "STU-001",
                studentName = student?.User?.FullName ?? "Student",
                semesterNumber,
                batch,
                sectionName,
                departmentName
            },
            summary = new
            {
                activeCount,
                releasedCount,
                extraCount
            }
        });
    }

    [HttpGet]
    public async Task<IActionResult> ProfileData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        var student = await _dbContext.Students
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .Include(s => s.Section)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId.Value, ct);

        if (student == null)
        {
            // CR profile fallback
            var crSection = await _dbContext.Sections
                .Include(s => s.Department)
                .Include(s => s.Semester)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.ClassRepresentativeUserId == userId.Value, ct);

            return JsonCamel(new
            {
                success = true,
                data = new
                {
                    fullName = user?.FullName ?? string.Empty,
                    email = user?.Email ?? string.Empty,
                    studentIdNumber = "CR-" + (user?.Id.ToString() ?? "0"),
                    departmentName = crSection?.Department?.Name ?? "Computer Science & Engineering",
                    semesterNumber = crSection?.Semester?.SemesterNumber ?? 4,
                    batch = crSection?.Semester?.Batch ?? "10th",
                    sectionName = crSection?.SectionName ?? "A",
                    enrollmentSession = crSection?.Semester?.AcademicYear ?? "2023-2024",
                    phoneNumber = user?.PhoneNumber ?? string.Empty
                }
            });
        }

        return JsonCamel(new
        {
            success = true,
            data = new
            {
                fullName = user?.FullName ?? string.Empty,
                email = user?.Email ?? string.Empty,
                studentIdNumber = student.StudentIdNumber,
                departmentName = student.Department?.Name ?? "Computer Science & Engineering",
                semesterNumber = student.Semester?.SemesterNumber ?? 4,
                batch = student.Semester?.Batch ?? "10th",
                sectionName = student.Section?.SectionName ?? "A",
                enrollmentSession = student.EnrollmentSession,
                phoneNumber = user?.PhoneNumber ?? string.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([FromBody] StudentProfileUpdateDto dto, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        if (user == null) return NotFound(new { success = false, message = "User not found." });

        if (dto.PhoneNumber != null)
        {
            user.PhoneNumber = dto.PhoneNumber.Trim();
        }

        await _dbContext.SaveChangesAsync(ct);
        await _auditService.LogEventAsync(
            userId.Value,
            user.FullName,
            "Student",
            "UPDATE",
            "User/Admin",
            "User",
            user.Id.ToString(),
            user.FullName,
            "Student updated contact details",
            ct);

        return JsonCamel(new
        {
            success = true,
            message = "Profile updated successfully.",
            data = new
            {
                fullName = user.FullName,
                email = user.Email,
                phoneNumber = user.PhoneNumber
            }
        });
    }
}

public class StudentTimetableEntryDto
{
    public int Id { get; set; }
    public int ScheduleId { get; set; }
    public int? ReservationId { get; set; }
    public DateOnly? ClassDate { get; set; }
    public string DateLabel { get; set; } = string.Empty;
    public string Day { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string Period { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string CourseId { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string Teacher { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsReleased { get; set; }
    public bool IsExtra { get; set; }
}

