using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class ScheduleConfirmationService : IScheduleConfirmationService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICampusCalendarService _calendarService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly ILogger<ScheduleConfirmationService> _logger;

    public ScheduleConfirmationService(
        CampusSyncDbContext dbContext,
        ICampusCalendarService calendarService,
        INotificationService notificationService,
        IAuditService auditService,
        ILogger<ScheduleConfirmationService> logger)
    {
        _dbContext = dbContext;
        _calendarService = calendarService;
        _notificationService = notificationService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<TeacherNextTeachingDayViewModel> GetTeacherNextTeachingDayScheduleAsync(
        int teacherId,
        DateOnly? overrideDate = null,
        DateTime? currentUtc = null,
        CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TeacherId == teacherId, ct);

        var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone));
        var targetDate = overrideDate ?? _calendarService.GetNextTeachingDate(today);
        var sqlDayOfWeek = _calendarService.GetSqlDayOfWeek(targetDate);
        var deadlineStatus = _calendarService.GetDeadlineStatus(targetDate, currentUtc);
        var deadlineUtc = _calendarService.GetConfirmationDeadline(targetDate);

        var schedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Room)
            .Include(cs => cs.Confirmations.Where(c => c.ClassDate == targetDate))
            .Where(cs => cs.TeacherId == teacherId &&
                         cs.DayOfWeek == sqlDayOfWeek &&
                         cs.IsVerified &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .OrderBy(cs => cs.TimeSlot.StartTime)
            .ToListAsync(ct);

        var items = new List<TeacherScheduleItemViewModel>();

        foreach (var cs in schedules)
        {
            var conf = cs.Confirmations.FirstOrDefault();
            var status = conf?.ConfirmationStatus ?? "Pending";

            // If still pending but deadline has passed, evaluate as AutoReleased view
            var isPastDeadline = deadlineStatus.IsPassed;
            if (status == "Pending" && isPastDeadline)
            {
                status = "AutoReleased";
            }

            items.Add(new TeacherScheduleItemViewModel
            {
                ScheduleId = cs.ScheduleId,
                ClassDate = targetDate,
                DayOfWeek = cs.DayOfWeek,
                DayName = cs.DayName,
                SlotNumber = cs.SlotNumber,
                SlotLabel = cs.TimeSlot?.Label ?? $"Slot {cs.SlotNumber}",
                StartTime = cs.TimeSlot?.StartTime ?? new TimeOnly(9, 0),
                EndTime = cs.TimeSlot?.EndTime ?? new TimeOnly(10, 0),
                OfferingId = cs.OfferingId,
                CourseId = cs.CourseOffering?.CourseId ?? 0,
                CourseCode = cs.CourseOffering?.Course?.CourseCode ?? string.Empty,
                CourseTitle = cs.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                CourseType = cs.CourseOffering?.Course?.CourseType ?? "Theory",
                SectionId = cs.CourseOffering?.SectionId ?? 0,
                SectionName = cs.CourseOffering?.Section?.SectionName ?? string.Empty,
                RoomId = cs.RoomId,
                RoomNumber = cs.Room?.RoomNumber ?? string.Empty,
                Building = cs.Room?.Building ?? string.Empty,
                RoomType = cs.Room?.Type ?? "Classroom",
                ConfirmationStatus = status,
                ConfirmedAt = conf?.ConfirmedAt,
                Deadline = deadlineUtc,
                IsPastDeadline = isPastDeadline,
                Remarks = conf?.Remarks
            });
        }

        return new TeacherNextTeachingDayViewModel
        {
            TeacherId = teacherId,
            TeacherName = teacher?.User?.FullName ?? "Teacher",
            TeacherEmail = teacher?.User?.Email ?? string.Empty,
            LecturerInitials = teacher?.LecturerInitials,
            TodayDate = today,
            TodayDayName = _calendarService.GetDayName(today),
            NextTeachingDate = targetDate,
            NextTeachingDayName = _calendarService.GetDayName(targetDate),
            DeadlineStatus = deadlineStatus,
            TotalClasses = items.Count,
            PendingCount = items.Count(i => i.ConfirmationStatus == "Pending"),
            ConfirmedCount = items.Count(i => i.ConfirmationStatus == "Confirmed"),
            DeclinedCount = items.Count(i => i.ConfirmationStatus == "Declined"),
            AutoReleasedCount = items.Count(i => i.ConfirmationStatus == "AutoReleased"),
            Classes = items
        };
    }

    public async Task<(bool Success, string? Error)> ConfirmClassAsync(
        int scheduleId,
        int teacherUserId,
        DateOnly? overrideDate = null,
        string? remarks = null,
        DateTime? currentUtc = null,
        CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.UserId == teacherUserId, ct);

        if (teacher == null)
            return (false, "Authenticated user is not registered as a teacher.");

        if (teacher.Status != "Active")
            return (false, "Inactive teacher accounts cannot confirm schedule slots.");

        var schedule = await _dbContext.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Room)
            .FirstOrDefaultAsync(cs => cs.ScheduleId == scheduleId, ct);

        if (schedule == null)
            return (false, "Scheduled class not found.");

        if (schedule.TeacherId != teacher.TeacherId)
            return (false, "You are not authorized to confirm a class scheduled for another teacher.");

        if (!schedule.IsVerified)
            return (false, "Cannot confirm an unverified schedule slot.");

        if (schedule.CourseOffering?.IsActive != true || schedule.CourseOffering?.Semester?.IsActive != true)
            return (false, "Cannot confirm a class under an inactive offering or semester (BR-14).");

        var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
        var campusToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone));
        var classDate = overrideDate ?? _calendarService.GetNextTeachingDate(campusToday);

        if (!_calendarService.IsTeachingDay(classDate) || _calendarService.GetSqlDayOfWeek(classDate) != schedule.DayOfWeek)
            return (false, "Selected date does not match this class schedule's teaching day.");

        // BR-01: Check deadline
        if (_calendarService.IsPastConfirmationDeadline(classDate, nowUtc))
            return (false, "Confirmation deadline (9:00 PM BST) has passed.");

        var confirmation = await _dbContext.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == scheduleId && c.ClassDate == classDate, ct);

        if (confirmation != null)
        {
            if (confirmation.ConfirmationStatus == "Confirmed")
            {
                // Idempotent success
                return (true, null);
            }

            if (confirmation.ConfirmationStatus == "Declined" || confirmation.ConfirmationStatus == "AutoReleased")
            {
                return (false, "Cannot confirm a class that has already been declined or released.");
            }

            confirmation.ConfirmationStatus = "Confirmed";
            confirmation.ConfirmedAt = nowUtc;
            confirmation.Remarks = remarks;
        }
        else
        {
            var deadlineUtc = _calendarService.GetConfirmationDeadline(classDate);
            confirmation = new ClassConfirmation
            {
                ScheduleId = scheduleId,
                ClassDate = classDate,
                TeacherId = teacher.TeacherId,
                ConfirmationStatus = "Confirmed",
                Deadline = deadlineUtc,
                ConfirmedAt = nowUtc,
                Remarks = remarks,
                CreatedAt = _calendarService.GetCampusNowUtc()
            };
            _dbContext.ClassConfirmations.Add(confirmation);
        }

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException dbEx) when (IsUniqueConstraintViolation(dbEx))
        {
            _dbContext.ChangeTracker.Clear();
            var existing = await _dbContext.ClassConfirmations
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ScheduleId == scheduleId && c.ClassDate == classDate, ct);
            if (existing?.ConfirmationStatus == "Confirmed")
            {
                return (true, null);
            }
            return (false, "This class already has a conflicting confirmation decision for the selected date.");
        }

        var courseCode = schedule.CourseOffering?.Course?.CourseCode ?? "Class";
        var roomNum = schedule.Room?.RoomNumber ?? "Assigned Room";

        // Notify confirming teacher
        await _notificationService.CreateNotificationAsync(
            teacher.UserId,
            "Class confirmed",
            $"You confirmed {courseCode} for {classDate:yyyy-MM-dd} in {roomNum}.",
            "success",
            "Schedule",
            "ClassSchedule",
            scheduleId.ToString(),
            ct);

        // Notify enrolled students (BR-10)
        var studentUserIds = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Include(ce => ce.Student)
            .Where(ce => ce.OfferingId == schedule.OfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
            .Select(ce => ce.Student.UserId)
            .ToListAsync(ct);

        if (studentUserIds.Any())
        {
            await _notificationService.CreateBulkNotificationsAsync(
                studentUserIds,
                "Class confirmed",
                $"{courseCode} has been confirmed by {teacher.User.FullName} for {classDate:yyyy-MM-dd} in {roomNum}.",
                "success",
                "Schedule",
                "ClassSchedule",
                scheduleId.ToString(),
                ct);
        }

        // Audit logging (BR-15)
        await _auditService.LogEventAsync(
            teacher.UserId,
            teacher.User.FullName,
            "Teacher",
            "Class confirmation",
            "Schedule",
            "ClassSchedule",
            scheduleId.ToString(),
            $"{courseCode} ({roomNum})",
            $"Teacher confirmed class on {classDate:yyyy-MM-dd}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeclineClassAsync(
        int scheduleId,
        int teacherUserId,
        string? remarks = null,
        DateOnly? overrideDate = null,
        DateTime? currentUtc = null,
        CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.UserId == teacherUserId, ct);

        if (teacher == null)
            return (false, "Authenticated user is not registered as a teacher.");

        if (teacher.Status != "Active")
            return (false, "Inactive teacher accounts cannot decline schedule slots.");

        var schedule = await _dbContext.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Room)
            .FirstOrDefaultAsync(cs => cs.ScheduleId == scheduleId, ct);

        if (schedule == null)
            return (false, "Scheduled class not found.");

        if (schedule.TeacherId != teacher.TeacherId)
            return (false, "You are not authorized to decline a class scheduled for another teacher.");

        if (!schedule.IsVerified)
            return (false, "Cannot decline an unverified schedule slot.");

        if (schedule.CourseOffering?.IsActive != true || schedule.CourseOffering?.Semester?.IsActive != true)
            return (false, "Cannot decline a class under an inactive offering or semester (BR-14).");

        var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
        var campusToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone));
        var classDate = overrideDate ?? _calendarService.GetNextTeachingDate(campusToday);

        if (!_calendarService.IsTeachingDay(classDate) || _calendarService.GetSqlDayOfWeek(classDate) != schedule.DayOfWeek)
            return (false, "Selected date does not match this class schedule's teaching day.");

        // BR-01: Check deadline
        if (_calendarService.IsPastConfirmationDeadline(classDate, nowUtc))
            return (false, "Confirmation deadline (9:00 PM BST) has passed.");

        var confirmation = await _dbContext.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == scheduleId && c.ClassDate == classDate, ct);

        if (confirmation != null)
        {
            if (confirmation.ConfirmationStatus == "Declined")
            {
                // Idempotent success
                return (true, null);
            }

            if (confirmation.ConfirmationStatus == "Confirmed")
            {
                return (false, "Cannot decline a class that has already been confirmed.");
            }

            if (confirmation.ConfirmationStatus == "AutoReleased")
            {
                return (false, "Cannot decline a class that has already been automatically released.");
            }

            confirmation.ConfirmationStatus = "Declined";
            confirmation.ConfirmedAt = nowUtc;
            confirmation.Remarks = remarks;
        }
        else
        {
            var deadlineUtc = _calendarService.GetConfirmationDeadline(classDate);
            confirmation = new ClassConfirmation
            {
                ScheduleId = scheduleId,
                ClassDate = classDate,
                TeacherId = teacher.TeacherId,
                ConfirmationStatus = "Declined",
                Deadline = deadlineUtc,
                ConfirmedAt = nowUtc,
                Remarks = remarks,
                CreatedAt = _calendarService.GetCampusNowUtc()
            };
            _dbContext.ClassConfirmations.Add(confirmation);
        }

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException dbEx) when (IsUniqueConstraintViolation(dbEx))
        {
            _dbContext.ChangeTracker.Clear();
            var existing = await _dbContext.ClassConfirmations
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ScheduleId == scheduleId && c.ClassDate == classDate, ct);
            if (existing?.ConfirmationStatus == "Declined")
            {
                return (true, null);
            }
            return (false, "This class already has a conflicting confirmation decision for the selected date.");
        }

        var courseCode = schedule.CourseOffering?.Course?.CourseCode ?? "Class";
        var roomNum = schedule.Room?.RoomNumber ?? "Assigned Room";

        // Notify enrolled students of cancellation (BR-10)
        var studentUserIds = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Include(ce => ce.Student)
            .Where(ce => ce.OfferingId == schedule.OfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
            .Select(ce => ce.Student.UserId)
            .ToListAsync(ct);

        if (studentUserIds.Any())
        {
            await _notificationService.CreateBulkNotificationsAsync(
                studentUserIds,
                "Class Cancelled / Released",
                $"{courseCode} on {classDate:yyyy-MM-dd} in {roomNum} has been cancelled by the instructor.",
                "warning",
                "Schedule",
                "ClassSchedule",
                scheduleId.ToString(),
                ct);
        }

        // Notify teachers that slot is released for reservation
        var allTeacherUserIds = await _dbContext.Teachers
            .AsNoTracking()
            .Where(t => t.Status == "Active" && t.UserId != teacher.UserId)
            .Select(t => t.UserId)
            .ToListAsync(ct);

        if (allTeacherUserIds.Any())
        {
            await _notificationService.CreateBulkNotificationsAsync(
                allTeacherUserIds,
                "Slot Released for Reservation",
                $"{roomNum} has been released on {classDate:yyyy-MM-dd} ({courseCode} slot) and is available for reservation.",
                "info",
                "Reservation",
                "ClassSchedule",
                scheduleId.ToString(),
                ct);
        }

        // Audit logging (BR-15)
        await _auditService.LogEventAsync(
            teacher.UserId,
            teacher.User.FullName,
            "Teacher",
            "Class declined & slot released",
            "Schedule",
            "ClassSchedule",
            scheduleId.ToString(),
            $"{courseCode} in {roomNum}",
            $"Teacher declined class on {classDate:yyyy-MM-dd}; slot released to inventory",
            ct);

        return (true, null);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };
}
