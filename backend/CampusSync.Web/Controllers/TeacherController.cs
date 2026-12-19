using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

public class TeacherProfileUpdateDto
{
    public string? PhoneNumber { get; set; }
    public string? RoomNumber { get; set; }
}

[Authorize(Roles = "Teacher")]
public class TeacherController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUserService;
    private readonly CampusSyncDbContext _dbContext;
    private readonly IReservationService _reservationService;
    private readonly ICampusCalendarService _calendarService;
    private readonly IAuditService _auditService;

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

    public TeacherController(
        IDashboardService dashboardService,
        ICurrentUserService currentUserService,
        CampusSyncDbContext dbContext,
        IReservationService reservationService,
        ICampusCalendarService calendarService,
        IAuditService auditService)
    {
        _dashboardService = dashboardService;
        _currentUserService = currentUserService;
        _dbContext = dbContext;
        _reservationService = reservationService;
        _calendarService = calendarService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        var model = await _dashboardService.GetTeacherDashboardAsync(userId, ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DashboardData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        if (userId <= 0) return Unauthorized(new { success = false, message = "Not authenticated." });
        var model = await _dashboardService.GetTeacherDashboardAsync(userId, ct);
        return JsonCamel(new { success = true, data = model });
    }

    [HttpGet]
    public async Task<IActionResult> MySchedule([FromQuery] string? day, CancellationToken ct)
    {
        var teacherId = await _currentUserService.GetTeacherIdAsync(ct);
        if (!teacherId.HasValue)
        {
            return Forbid();
        }

        var today = _calendarService.GetCampusToday();
        var nextTeachingDate = _calendarService.GetNextTeachingDate(today);

        // Fetch regular class schedules
        var schedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .Include(cs => cs.Confirmations.Where(c => c.ClassDate == nextTeachingDate))
            .Where(cs => cs.TeacherId == teacherId.Value &&
                         cs.IsVerified &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .OrderBy(cs => cs.DayOfWeek)
            .ThenBy(cs => cs.TimeSlot.StartTime)
            .ToListAsync(ct);

        // Fetch teacher's approved / active slot reservations
        var reservations = await _reservationService.GetTeacherReservationsAsync(teacherId.Value, ct);

        var allEntries = new List<object>();

        foreach (var cs in schedules)
        {
            var conf = cs.Confirmations.FirstOrDefault();
            var status = conf?.ConfirmationStatus ?? "Pending";
            var remarks = status == "Confirmed"
                ? "Scheduled to take place"
                : (status == "Declined" || status == "AutoReleased")
                    ? "Cancelled / Released to department"
                    : "Awaiting 9:00 PM confirmation";

            allEntries.Add(new
            {
                scheduleId = cs.ScheduleId,
                day = cs.DayName,
                time = cs.TimeSlot?.Label ?? $"{cs.TimeSlot?.StartTime:hh\\:mm} - {cs.TimeSlot?.EndTime:hh\\:mm}",
                courseId = cs.CourseOffering?.Course?.CourseCode ?? string.Empty,
                courseName = cs.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                room = cs.Room != null ? $"{cs.Room.Building} {cs.Room.RoomNumber}" : "TBD",
                semester = cs.CourseOffering?.Semester?.Batch ?? "1",
                status = status,
                isExtra = false,
                remarks = remarks
            });
        }

        foreach (var r in reservations.Where(res => res.ReservationStatus == "Pending" || res.ReservationStatus == "Reserved"))
        {
            allEntries.Add(new
            {
                scheduleId = r.ReservationId,
                day = r.ClassDate.DayOfWeek.ToString(),
                time = r.FormattedTime,
                courseId = r.TargetCourseCode,
                courseName = $"{r.TargetCourseTitle} (Makeup/Extra)",
                room = $"{r.Building} {r.RoomNumber}",
                semester = r.TargetSectionName,
                status = "Reserved",
                isExtra = true,
                remarks = "Approved Extra Class"
            });
        }

        var assignedCount = schedules.Count;
        var confirmedCount = allEntries.Count(e => (string)((dynamic)e).status == "Confirmed");
        var releasedCount = allEntries.Count(e => (string)((dynamic)e).status == "Declined" || (string)((dynamic)e).status == "AutoReleased" || (string)((dynamic)e).status == "Released");
        var reservedCount = reservations.Count(r => r.ReservationStatus == "Pending" || r.ReservationStatus == "Reserved");

        if (!string.IsNullOrWhiteSpace(day) && !day.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            allEntries = allEntries.Where(e => ((string)((dynamic)e).day).Equals(day, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return JsonCamel(new
        {
            success = true,
            data = allEntries,
            summary = new
            {
                assignedCount,
                confirmedCount,
                releasedCount,
                reservedCount
            }
        });
    }

    [HttpGet]
    public async Task<IActionResult> ProfileData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        var teacher = await _dbContext.Teachers
            .Include(t => t.Department)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.UserId == userId.Value, ct);

        if (teacher == null) return NotFound(new { success = false, message = "Teacher profile not found." });

        return JsonCamel(new
        {
            success = true,
            data = new
            {
                teacherId = teacher.TeacherId,
                fullName = user?.FullName ?? string.Empty,
                email = user?.Email ?? string.Empty,
                designation = teacher.Designation,
                departmentName = teacher.Department?.Name ?? string.Empty,
                roomNumber = teacher.OfficeRoom ?? string.Empty,
                phoneNumber = user?.PhoneNumber ?? string.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([FromBody] TeacherProfileUpdateDto dto, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        var teacher = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.UserId == userId.Value, ct);

        if (teacher == null) return NotFound(new { success = false, message = "Teacher profile not found." });

        if (dto.RoomNumber != null) teacher.OfficeRoom = dto.RoomNumber.Trim();
        if (dto.PhoneNumber != null && user != null) user.PhoneNumber = dto.PhoneNumber.Trim();

        await _dbContext.SaveChangesAsync(ct);
        await _auditService.LogEventAsync(
            userId.Value,
            user?.FullName ?? "Teacher",
            "Teacher",
            "UPDATE",
            "User/Admin",
            "Teacher",
            teacher.TeacherId.ToString(),
            user?.FullName,
            "Updated teacher profile contact details",
            ct);

        return JsonCamel(new
        {
            success = true,
            message = "Profile updated successfully.",
            data = new
            {
                teacherId = teacher.TeacherId,
                fullName = user?.FullName ?? string.Empty,
                email = user?.Email ?? string.Empty,
                designation = teacher.Designation,
                roomNumber = teacher.OfficeRoom,
                phoneNumber = user?.PhoneNumber
            }
        });
    }
}
