using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class ConflictDetectionService : IConflictDetectionService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICampusCalendarService _calendarService;
    private readonly ILogger<ConflictDetectionService> _logger;

    public ConflictDetectionService(
        CampusSyncDbContext dbContext,
        ICampusCalendarService calendarService,
        ILogger<ConflictDetectionService> logger)
    {
        _dbContext = dbContext;
        _calendarService = calendarService;
        _logger = logger;
    }

    public async Task<ConflictCheckResult> CheckTeacherConflictAsync(
        int teacherId,
        DateOnly classDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        int? excludeReservationId = null,
        CancellationToken ct = default)
    {
        if (endTime <= startTime)
        {
            return new ConflictCheckResult
            {
                HasConflict = true,
                ConflictType = "validation",
                ConflictReason = "End time must be after start time."
            };
        }

        var sqlDayOfWeek = _calendarService.GetSqlDayOfWeek(classDate);

        // 1. Check regular scheduled classes for this teacher on this day of week
        // A class is an active commitment unless it has been explicitly Declined or AutoReleased for this specific class date.
        var teacherSchedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.Room)
            .Include(cs => cs.Confirmations.Where(c => c.ClassDate == classDate))
            .Where(cs => (cs.TeacherId == teacherId || cs.SecondaryTeacherId == teacherId) &&
                         cs.DayOfWeek == sqlDayOfWeek &&
                         cs.IsVerified &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .Where(cs => !excludeScheduleId.HasValue || cs.ScheduleId != excludeScheduleId.Value)
            .ToListAsync(ct);

        foreach (var cs in teacherSchedules)
        {
            var conf = cs.Confirmations.FirstOrDefault();
            var status = conf?.ConfirmationStatus ?? "Pending";

            // If the class for this date was declined or auto-released, teacher has no conflict
            if (status == "Declined" || status == "AutoReleased")
                continue;

            // Interval-overlap condition:
            // existing.StartTime < requested.EndTime AND existing.EndTime > requested.StartTime
            if (cs.TimeSlot.StartTime < endTime && cs.TimeSlot.EndTime > startTime)
            {
                var courseCode = cs.CourseOffering?.Course?.CourseCode ?? "Scheduled Class";
                var roomNum = cs.Room?.RoomNumber ?? "Assigned Room";
                return new ConflictCheckResult
                {
                    HasConflict = true,
                    ConflictType = "teacher",
                    ConflictReason = $"Teacher schedule conflict (BR-05): You already have {courseCode} in {roomNum} scheduled at {cs.TimeSlot.StartTime:hh\\:mm}-{cs.TimeSlot.EndTime:hh\\:mm} on {classDate:yyyy-MM-dd}."
                };
            }
        }

        // 2. Check active slot reservations for this teacher on this date
        var teacherReservations = await _dbContext.SlotReservations
            .AsNoTracking()
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.Room)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Where(sr => sr.ReservingTeacherId == teacherId && sr.ClassDate == classDate)
            .Where(sr => sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved")
            .Where(sr => !excludeReservationId.HasValue || sr.ReservationId != excludeReservationId.Value)
            .ToListAsync(ct);

        foreach (var res in teacherReservations)
        {
            if (res.TimeSlot.StartTime < endTime && res.TimeSlot.EndTime > startTime)
            {
                var courseCode = res.TargetOffering?.Course?.CourseCode ?? "Extra Class";
                var roomNum = res.Room?.RoomNumber ?? "Reserved Room";
                return new ConflictCheckResult
                {
                    HasConflict = true,
                    ConflictType = "teacher",
                    ConflictReason = $"Teacher reservation conflict (BR-05): You already hold an active reservation for {courseCode} in {roomNum} at {res.TimeSlot.StartTime:hh\\:mm}-{res.TimeSlot.EndTime:hh\\:mm} on {classDate:yyyy-MM-dd}."
                };
            }
        }

        return new ConflictCheckResult { HasConflict = false };
    }

    public async Task<ConflictCheckResult> CheckRoomConflictAsync(
        int roomId,
        DateOnly classDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        int? excludeReservationId = null,
        CancellationToken ct = default)
    {
        if (endTime <= startTime)
        {
            return new ConflictCheckResult
            {
                HasConflict = true,
                ConflictType = "validation",
                ConflictReason = "End time must be after start time."
            };
        }

        var sqlDayOfWeek = _calendarService.GetSqlDayOfWeek(classDate);

        // 1. Check regular scheduled classes in this room
        // If a class in this room was Declined or AutoReleased on classDate, that slot is released!
        var roomSchedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.Teacher).ThenInclude(t => t.User)
            .Include(cs => cs.Room)
            .Include(cs => cs.Confirmations.Where(c => c.ClassDate == classDate))
            .Where(cs => cs.RoomId == roomId &&
                         cs.DayOfWeek == sqlDayOfWeek &&
                         cs.IsVerified &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .Where(cs => !excludeScheduleId.HasValue || cs.ScheduleId != excludeScheduleId.Value)
            .ToListAsync(ct);

        foreach (var cs in roomSchedules)
        {
            var conf = cs.Confirmations.FirstOrDefault();
            var status = conf?.ConfirmationStatus ?? "Pending";

            // If the scheduled class occupying this room on this date was released or cancelled, it does not occupy the room
            if (status == "Declined" || status == "AutoReleased")
                continue;

            if (cs.TimeSlot.StartTime < endTime && cs.TimeSlot.EndTime > startTime)
            {
                var roomNum = cs.Room?.RoomNumber ?? $"Room #{roomId}";
                var courseCode = cs.CourseOffering?.Course?.CourseCode ?? "Class";
                var teacherName = cs.Teacher?.User?.FullName ?? "Faculty";
                return new ConflictCheckResult
                {
                    HasConflict = true,
                    ConflictType = "room",
                    ConflictReason = $"Room double-booking conflict (BR-06): {roomNum} is already occupied on {classDate:yyyy-MM-dd} at {cs.TimeSlot.StartTime:hh\\:mm}-{cs.TimeSlot.EndTime:hh\\:mm} by {courseCode} ({teacherName})."
                };
            }
        }

        // 2. Check active slot reservations in this room on this date
        var roomReservations = await _dbContext.SlotReservations
            .AsNoTracking()
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.Room)
            .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Where(sr => sr.RoomId == roomId && sr.ClassDate == classDate)
            .Where(sr => sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved")
            .Where(sr => !excludeReservationId.HasValue || sr.ReservationId != excludeReservationId.Value)
            .ToListAsync(ct);

        foreach (var res in roomReservations)
        {
            if (res.TimeSlot.StartTime < endTime && res.TimeSlot.EndTime > startTime)
            {
                var roomNum = res.Room?.RoomNumber ?? $"Room #{roomId}";
                var teacherName = res.ReservingTeacher?.User?.FullName ?? "Faculty";
                var courseCode = res.TargetOffering?.Course?.CourseCode ?? "Session";
                return new ConflictCheckResult
                {
                    HasConflict = true,
                    ConflictType = "room",
                    ConflictReason = $"Room double-booking conflict (BR-06): {roomNum} is already reserved on {classDate:yyyy-MM-dd} at {res.TimeSlot.StartTime:hh\\:mm}-{res.TimeSlot.EndTime:hh\\:mm} by {teacherName} for {courseCode}."
                };
            }
        }

        return new ConflictCheckResult { HasConflict = false };
    }

    public async Task<ConflictCheckResult> CheckAllConflictsAsync(
        int teacherId,
        int roomId,
        DateOnly classDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        int? excludeReservationId = null,
        CancellationToken ct = default)
    {
        var teacherCheck = await CheckTeacherConflictAsync(teacherId, classDate, startTime, endTime, excludeScheduleId, excludeReservationId, ct);
        if (teacherCheck.HasConflict)
        {
            return teacherCheck;
        }

        var roomCheck = await CheckRoomConflictAsync(roomId, classDate, startTime, endTime, excludeScheduleId, excludeReservationId, ct);
        if (roomCheck.HasConflict)
        {
            return roomCheck;
        }

        return new ConflictCheckResult { HasConflict = false };
    }
}
