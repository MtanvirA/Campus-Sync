using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize(Roles = "ClassRepresentative")]
public class CRController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUserService;
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly IAuditService _auditService;
    private readonly INoticeService _noticeService;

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

    public CRController(
        IDashboardService dashboardService,
        ICurrentUserService currentUserService,
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        IAuditService auditService,
        INoticeService noticeService)
    {
        _dashboardService = dashboardService;
        _currentUserService = currentUserService;
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _auditService = auditService;
        _noticeService = noticeService;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var userId = _currentUserService.UserId ?? 0;
        var model = await _dashboardService.GetCRDashboardAsync(userId, ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DashboardData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var model = await _dashboardService.GetCRDashboardAsync(userId.Value, ct);
        return JsonCamel(new { success = true, data = model });
    }

    [HttpGet]
    public async Task<IActionResult> SectionSchedule([FromQuery] string? day, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var sectionId = await _courseAccessService.GetCrRepresentedSectionIdAsync(userId.Value, ct);
        if (!sectionId.HasValue)
        {
            return Forbid();
        }

        var section = await _dbContext.Sections
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SectionId == sectionId.Value, ct);

        // Fetch verified routine schedule for represented section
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

        // Fetch latest confirmations
        var scheduleIds = schedules.Select(s => s.ScheduleId).ToList();
        var confirmations = await _dbContext.ClassConfirmations
            .Where(c => scheduleIds.Contains(c.ScheduleId))
            .OrderByDescending(c => c.ClassDate)
            .AsNoTracking()
            .ToListAsync(ct);

        // Fetch approved extra / makeup reservations
        var reservations = await _dbContext.SlotReservations
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.Room)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
            .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
            .Where(sr => sr.TargetOffering.SectionId == sectionId.Value &&
                        sr.TargetOffering.IsActive &&
                        sr.TargetOffering.Semester.IsActive &&
                        (sr.ReservationStatus == "Reserved" || sr.ReservationStatus == "Confirmed"))
            .AsNoTracking()
            .ToListAsync(ct);

        var entries = new List<object>();

        foreach (var cs in schedules)
        {
            var conf = confirmations.FirstOrDefault(c => c.ScheduleId == cs.ScheduleId);
            var isDeclined = conf != null && (conf.ConfirmationStatus == "Declined" || conf.ConfirmationStatus == "AutoReleased");
            var isPending = conf == null || conf.ConfirmationStatus == "Pending";
            var status = isDeclined ? "Declined" : (isPending ? "Pending" : "Confirmed");

            var timeStr = cs.TimeSlot != null
                ? $"{cs.TimeSlot.StartTime:hh\\:mm} - {cs.TimeSlot.EndTime:hh\\:mm}"
                : "09:00 - 09:40";

            entries.Add(new
            {
                id = cs.ScheduleId,
                scheduleId = cs.ScheduleId,
                day = cs.DayName,
                slotNumber = cs.SlotNumber,
                period = $"Period {cs.SlotNumber}",
                time = timeStr,
                courseId = cs.CourseOffering?.Course?.CourseCode ?? string.Empty,
                courseCode = cs.CourseOffering?.Course?.CourseCode ?? string.Empty,
                courseName = cs.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                course = cs.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                room = cs.Room != null ? $"{cs.Room.Building} - {cs.Room.RoomNumber}" : "TBD",
                teacher = cs.CourseOffering?.PrimaryTeacher?.User?.FullName ?? "Faculty",
                section = section?.SectionName ?? "A",
                status = status,
                isReleased = isDeclined,
                isExtra = false
            });
        }

        foreach (var r in reservations)
        {
            var dayName = r.ClassDate.DayOfWeek.ToString();
            var timeStr = r.TimeSlot != null
                ? $"{r.TimeSlot.StartTime:hh\\:mm} - {r.TimeSlot.EndTime:hh\\:mm}"
                : "09:00 - 09:40";

            entries.Add(new
            {
                id = -r.ReservationId,
                scheduleId = r.OriginalScheduleId,
                day = dayName,
                slotNumber = r.SlotNumber,
                period = $"Period {r.SlotNumber}",
                time = timeStr,
                courseId = r.TargetOffering?.Course?.CourseCode ?? string.Empty,
                courseCode = r.TargetOffering?.Course?.CourseCode ?? string.Empty,
                courseName = r.TargetOffering?.Course?.CourseTitle ?? string.Empty,
                course = r.TargetOffering?.Course?.CourseTitle ?? string.Empty,
                room = r.Room != null ? $"{r.Room.Building} - {r.Room.RoomNumber}" : "TBD",
                teacher = r.ReservingTeacher?.User?.FullName ?? "Faculty",
                section = section?.SectionName ?? "A",
                status = "Extra / Makeup",
                isReleased = false,
                isExtra = true
            });
        }

        var activeCount = entries.Count(e => !(bool)((dynamic)e).isReleased && !(bool)((dynamic)e).isExtra);
        var releasedCount = entries.Count(e => (bool)((dynamic)e).isReleased);
        var extraCount = entries.Count(e => (bool)((dynamic)e).isExtra);

        if (!string.IsNullOrWhiteSpace(day) && !day.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            entries = entries.Where(e => ((string)((dynamic)e).day).Equals(day, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return JsonCamel(new
        {
            success = true,
            data = entries,
            sectionInfo = new
            {
                sectionId = section?.SectionId ?? sectionId.Value,
                sectionName = section?.SectionName ?? "A",
                semesterNumber = section?.Semester?.SemesterNumber ?? 4,
                batch = section?.Semester?.Batch ?? "10th",
                departmentName = section?.Department?.Name ?? "Computer Science & Engineering"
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
    public async Task<IActionResult> SectionNotices(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var sectionId = await _courseAccessService.GetCrRepresentedSectionIdAsync(userId.Value, ct);
        if (!sectionId.HasValue) return Forbid();

        var notices = await _dbContext.Notices
            .Include(n => n.AuthorUser)
            .Include(n => n.Section)
            .Where(n => n.SectionId == sectionId.Value && n.IsActive)
            .OrderByDescending(n => n.PublishedAt)
            .AsNoTracking()
            .ToListAsync(ct);

        var dtos = notices.Select(n => new NoticeDto
        {
            NoticeId = n.NoticeId,
            Title = n.Title,
            Body = n.Body,
            AudienceScope = n.AudienceScope,
            SectionId = n.SectionId,
            SectionName = n.Section?.SectionName,
            AuthorUserId = n.AuthorUserId,
            AuthorName = n.AuthorUser?.FullName ?? "CR",
            AuthorRole = n.AuthorRole,
            PublishedAt = n.PublishedAt,
            IsActive = n.IsActive,
            CanEditOrDelete = n.AuthorUserId == userId.Value
        }).ToList();

        return JsonCamel(new
        {
            success = true,
            data = dtos,
            representedSectionId = sectionId.Value
        });
    }

    [HttpGet]
    public async Task<IActionResult> ProfileData(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        var sectionId = await _courseAccessService.GetCrRepresentedSectionIdAsync(userId.Value, ct);

        Section? section = null;
        if (sectionId.HasValue)
        {
            section = await _dbContext.Sections
                .Include(s => s.Department)
                .Include(s => s.Semester)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SectionId == sectionId.Value, ct);
        }

        return JsonCamel(new
        {
            success = true,
            data = new
            {
                fullName = user?.FullName ?? string.Empty,
                email = user?.Email ?? string.Empty,
                studentIdNumber = "CR-" + (user?.Id.ToString() ?? "0"),
                departmentName = section?.Department?.Name ?? "Computer Science & Engineering",
                semesterNumber = section?.Semester?.SemesterNumber ?? 4,
                batch = section?.Semester?.Batch ?? "10th",
                representedSectionId = section?.SectionId ?? 0,
                representedSectionName = section?.SectionName ?? "A",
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
            "ClassRepresentative",
            "UPDATE",
            "User/Admin",
            "User",
            user.Id.ToString(),
            user.FullName,
            "CR updated contact details",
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
