using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class ReservationService : IReservationService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICampusCalendarService _calendarService;
    private readonly IConflictDetectionService _conflictService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(
        CampusSyncDbContext dbContext,
        ICampusCalendarService calendarService,
        IConflictDetectionService conflictService,
        INotificationService notificationService,
        IAuditService auditService,
        ILogger<ReservationService> logger)
    {
        _dbContext = dbContext;
        _calendarService = calendarService;
        _conflictService = conflictService;
        _notificationService = notificationService;
        _auditService = auditService;
        _logger = logger;
    }

    public Task<List<AvailableReleasedSlotDto>> GetAvailableReleasedSlotsAsync(
        DateOnly? targetDate = null,
        CancellationToken ct = default)
    {
        return GetAvailableReleasedSlotsAsync(targetDate, null, ct);
    }

    public async Task<List<AvailableReleasedSlotDto>> GetAvailableReleasedSlotsAsync(
        DateOnly? targetDate,
        DateTime? currentUtc,
        CancellationToken ct = default)
    {
        var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
        var campusNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone);
        var today = DateOnly.FromDateTime(campusNow);
        var nowTime = TimeOnly.FromDateTime(campusNow);

        var date = targetDate ?? _calendarService.GetNextTeachingDate(today);

        // Past dates cannot have available reservations
        if (date < today)
        {
            return new List<AvailableReleasedSlotDto>();
        }

        // Query released confirmations for target date (BR-03) under active semester/offering/room
        var releasedSlots = await _dbContext.ClassConfirmations
            .AsNoTracking()
            .Include(cc => cc.ClassSchedule).ThenInclude(cs => cs.TimeSlot)
            .Include(cc => cc.ClassSchedule).ThenInclude(cs => cs.Room)
            .Include(cc => cc.ClassSchedule).ThenInclude(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cc => cc.ClassSchedule).ThenInclude(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cc => cc.Teacher).ThenInclude(t => t.User)
            .Where(cc => cc.ClassDate == date &&
                         (cc.ConfirmationStatus == "Declined" || cc.ConfirmationStatus == "AutoReleased") &&
                         cc.ClassSchedule.IsVerified &&
                         cc.ClassSchedule.CourseOffering.IsActive &&
                         cc.ClassSchedule.CourseOffering.Semester.IsActive &&
                         cc.ClassSchedule.Room.IsAvailable)
            .OrderBy(cc => cc.ClassSchedule.TimeSlot.StartTime)
            .ToListAsync(ct);

        // A released slot whose scheduled time has already started or passed must not be offered as an available reservation for the current day
        if (date == today)
        {
            releasedSlots = releasedSlots
                .Where(cc => cc.ClassSchedule.TimeSlot.StartTime > nowTime)
                .ToList();
        }

        // Exclude slots that already have an active reservation (BR-03: available inventory only)
        var scheduleIds = releasedSlots.Select(cc => cc.ScheduleId).Distinct().ToList();
        var activeReservedScheduleIds = (await _dbContext.SlotReservations
            .AsNoTracking()
            .Where(sr => scheduleIds.Contains(sr.OriginalScheduleId) &&
                         sr.ClassDate == date &&
                         (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"))
            .Select(sr => sr.OriginalScheduleId)
            .Distinct()
            .ToListAsync(ct))
            .ToHashSet();

        return releasedSlots
            .Where(cc => !activeReservedScheduleIds.Contains(cc.ScheduleId))
            .Select(cc => new AvailableReleasedSlotDto
            {
                ConfirmationId = cc.ConfirmationId,
                ScheduleId = cc.ScheduleId,
                ClassDate = cc.ClassDate,
                DayOfWeek = cc.ClassSchedule.DayOfWeek,
                DayName = cc.ClassSchedule.DayName,
                SlotNumber = cc.ClassSchedule.SlotNumber,
                SlotLabel = cc.ClassSchedule.TimeSlot.Label,
                StartTime = cc.ClassSchedule.TimeSlot.StartTime,
                EndTime = cc.ClassSchedule.TimeSlot.EndTime,
                RoomId = cc.ClassSchedule.RoomId,
                RoomNumber = cc.ClassSchedule.Room.RoomNumber,
                Building = cc.ClassSchedule.Room.Building,
                RoomType = cc.ClassSchedule.Room.Type,
                RoomCapacity = cc.ClassSchedule.Room.Capacity,
                CourseId = cc.ClassSchedule.CourseOffering.CourseId,
                OriginalCourseCode = cc.ClassSchedule.CourseOffering.Course.CourseCode,
                OriginalCourseTitle = cc.ClassSchedule.CourseOffering.Course.CourseTitle,
                OriginalSectionId = cc.ClassSchedule.CourseOffering.SectionId,
                OriginalSectionName = cc.ClassSchedule.CourseOffering.Section.SectionName,
                OriginalTeacherId = cc.TeacherId,
                OriginalTeacherName = cc.Teacher.User.FullName,
                OriginalTeacherInitials = cc.Teacher.LecturerInitials,
                ReleaseReason = cc.ConfirmationStatus,
                ReleasedAt = cc.ConfirmedAt,
                Remarks = cc.Remarks,
                ReservationStatus = "Available"
            }).ToList();
    }

    public Task<(bool Success, string? Error, SlotReservationDto? Reservation)> CreateReservationAsync(
        CreateReservationRequest request,
        int teacherUserId,
        CancellationToken ct = default)
    {
        return CreateReservationAsync(request, teacherUserId, null, ct);
    }

    public async Task<(bool Success, string? Error, SlotReservationDto? Reservation)> CreateReservationAsync(
        CreateReservationRequest request,
        int teacherUserId,
        DateTime? currentUtc,
        CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.UserId == teacherUserId, ct);

        if (teacher == null)
            return (false, "Authenticated user is not registered as a teacher.", null);

        if (teacher.Status != "Active")
            return (false, "Inactive teacher accounts cannot reserve schedule slots.", null);

        // Validate target offering
        var targetOffering = await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Section)
            .Include(co => co.Semester)
            .FirstOrDefaultAsync(co => co.OfferingId == request.TargetOfferingId, ct);

        if (targetOffering == null)
            return (false, "Target course offering not found.", null);

        if (!targetOffering.IsActive || targetOffering.Semester?.IsActive != true)
            return (false, "Cannot reserve slots for an inactive course offering or semester (BR-14).", null);

        // Verify that the target offering is assigned to the authenticated teacher
        if (targetOffering.PrimaryTeacherId != teacher.TeacherId)
            return (false, "You are not eligible to reserve slots for a course offering not assigned to you.", null);

        var enrolledCount = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .CountAsync(ce => ce.OfferingId == request.TargetOfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"), ct);

        string? conflictAuditTarget = null;
        string? conflictAuditReason = null;
        SlotReservation? createdReservation = null;
        Room? reservedRoom = null;
        ClassSchedule? reservedSchedule = null;
        bool isNewlyCreated = false;

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        var result = await strategy.ExecuteAsync<(bool Success, string? Error, SlotReservationDto? Reservation)>(async () =>
        {
            await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                // Serialize competing attempts for the same (OriginalScheduleId, ClassDate) across
                // all app instances under SQL Server READ_COMMITTED_SNAPSHOT until tx commits/rolls back.
                var lockResource = $"CampusSync:ReserveSlot:{request.OriginalScheduleId}:{request.ClassDate:yyyy-MM-dd}";
                var lockResult = await AcquireSlotReservationAppLockAsync(lockResource, tx, ct);
                if (lockResult < 0)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    _logger.LogWarning("Could not acquire reservation app lock for {LockResource} (sp_getapplock={LockResult}).",
                        lockResource, lockResult);
                    return (false, "Unable to process the reservation right now due to high concurrency. Please try again.", null);
                }
                // Fetch the original schedule with timeslot, room, and offering/semester
                var originalSchedule = await _dbContext.ClassSchedules
                    .Include(cs => cs.TimeSlot)
                    .Include(cs => cs.Room)
                    .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
                    .FirstOrDefaultAsync(cs => cs.ScheduleId == request.OriginalScheduleId, ct);

                if (originalSchedule == null)
                    return (false, "The selected schedule slot does not exist.", null);

                if (!originalSchedule.IsVerified || originalSchedule.CourseOffering?.IsActive != true || originalSchedule.CourseOffering?.Semester?.IsActive != true)
                    return (false, "Cannot reserve a slot from an unverified or inactive schedule.", null);

                if (!_calendarService.IsTeachingDay(request.ClassDate) || _calendarService.GetSqlDayOfWeek(request.ClassDate) != originalSchedule.DayOfWeek)
                    return (false, "Requested date does not match the released slot's teaching day.", null);

                // Reject past dates or elapsed time slots on current date
                var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
                var campusNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone);
                var today = DateOnly.FromDateTime(campusNow);
                var nowTime = TimeOnly.FromDateTime(campusNow);

                if (request.ClassDate < today || (request.ClassDate == today && originalSchedule.TimeSlot.StartTime <= nowTime))
                {
                    return (false, "Cannot reserve a past or elapsed time slot.", null);
                }

                var targetRoomId = request.CustomRoomId ?? originalSchedule.RoomId;
                var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomId == targetRoomId, ct);
                if (room == null || !room.IsAvailable)
                    return (false, "Selected room is invalid or unavailable.", null);

                if (room.Capacity > 0 && enrolledCount > room.Capacity)
                    return (false, $"Selected room {room.RoomNumber} (capacity {room.Capacity}) cannot accommodate {enrolledCount} enrolled students.", null);

                // Verify the slot is indeed released
                var confirmation = await _dbContext.ClassConfirmations
                    .FirstOrDefaultAsync(c => c.ScheduleId == request.OriginalScheduleId && c.ClassDate == request.ClassDate, ct);

                if (confirmation == null || (confirmation.ConfirmationStatus != "Declined" && confirmation.ConfirmationStatus != "AutoReleased"))
                {
                    return (false, "This schedule slot has not been released and is not available for reservation.", null);
                }

                // Check existing active reservations for this schedule and date (First-Come, First-Served)
                var existingActiveReservation = await _dbContext.SlotReservations
                    .Include(sr => sr.TimeSlot)
                    .Include(sr => sr.Room)
                    .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
                    .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
                    .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
                    .FirstOrDefaultAsync(sr =>
                        sr.OriginalScheduleId == request.OriginalScheduleId &&
                        sr.ClassDate == request.ClassDate &&
                        (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"), ct);

                if (existingActiveReservation != null)
                {
                    // Idempotency: If this exact teacher already reserved this slot for this offering, return success!
                    if (existingActiveReservation.ReservingTeacherId == teacher.TeacherId &&
                        existingActiveReservation.TargetOfferingId == request.TargetOfferingId)
                    {
                        return (true, null, MapToDto(existingActiveReservation));
                    }

                    if (existingActiveReservation.ReservingTeacherId == teacher.TeacherId)
                    {
                        return (false, "You have already reserved this released slot for a different course offering.", null);
                    }

                    return (false, "This released slot has already been reserved by another teacher (First-Come, First-Served).", null);
                }

                // Teacher conflict detection (BR-05)
                var teacherConflict = await _conflictService.CheckTeacherConflictAsync(
                    teacher.TeacherId,
                    request.ClassDate,
                    originalSchedule.TimeSlot.StartTime,
                    originalSchedule.TimeSlot.EndTime,
                    excludeScheduleId: request.OriginalScheduleId,
                    ct: ct);

                if (teacherConflict.HasConflict)
                {
                    conflictAuditTarget = $"{originalSchedule.Room.RoomNumber} on {request.ClassDate:yyyy-MM-dd}";
                    conflictAuditReason = teacherConflict.ConflictReason;
                    return (false, teacherConflict.ConflictReason, null);
                }

                // Room double-booking prevention (BR-06)
                var roomConflict = await _conflictService.CheckRoomConflictAsync(
                    targetRoomId,
                    request.ClassDate,
                    originalSchedule.TimeSlot.StartTime,
                    originalSchedule.TimeSlot.EndTime,
                    excludeScheduleId: request.OriginalScheduleId,
                    ct: ct);

                if (roomConflict.HasConflict)
                {
                    conflictAuditTarget = $"{room.RoomNumber} on {request.ClassDate:yyyy-MM-dd}";
                    conflictAuditReason = roomConflict.ConflictReason;
                    return (false, roomConflict.ConflictReason, null);
                }

                // Create reservation (keep transaction short: commit immediately before notifications/audit)
                var reservation = new SlotReservation
                {
                    OriginalScheduleId = request.OriginalScheduleId,
                    ClassDate = request.ClassDate,
                    SlotNumber = originalSchedule.SlotNumber,
                    RoomId = targetRoomId,
                    ReservingTeacherId = teacher.TeacherId,
                    TargetOfferingId = request.TargetOfferingId,
                    Purpose = request.Purpose.Trim(),
                    ReservationStatus = "Reserved",
                    ReservedAt = nowUtc
                };

                _dbContext.SlotReservations.Add(reservation);
                await _dbContext.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                createdReservation = reservation;
                reservedRoom = room;
                reservedSchedule = originalSchedule;
                isNewlyCreated = true;

                // Re-fetch populated reservation for DTO
                var created = await _dbContext.SlotReservations
                    .AsNoTracking()
                    .Include(sr => sr.TimeSlot)
                    .Include(sr => sr.Room)
                    .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
                    .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
                    .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
                    .FirstAsync(sr => sr.ReservationId == reservation.ReservationId, ct);

                return (true, null, MapToDto(created));
            }
            catch (DbUpdateException dbEx) when (IsUniqueConstraintViolation(dbEx))
            {
                await tx.RollbackAsync(CancellationToken.None);
                _dbContext.ChangeTracker.Clear();
                _logger.LogWarning(dbEx, "Concurrency collision reserving slot {ScheduleId} on {Date}", request.OriginalScheduleId, request.ClassDate);

                // Check if same teacher + same offering won concurrently (idempotent replay)
                var existingSameTeacher = await _dbContext.SlotReservations
                    .AsNoTracking()
                    .Include(sr => sr.TimeSlot)
                    .Include(sr => sr.Room)
                    .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
                    .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
                    .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
                    .FirstOrDefaultAsync(sr =>
                        sr.OriginalScheduleId == request.OriginalScheduleId &&
                        sr.ClassDate == request.ClassDate &&
                        sr.ReservingTeacherId == teacher.TeacherId &&
                        sr.TargetOfferingId == request.TargetOfferingId &&
                        (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"), ct);

                if (existingSameTeacher != null)
                {
                    return (true, null, MapToDto(existingSameTeacher));
                }

                var innerMsg = dbEx.InnerException?.Message ?? string.Empty;
                if (innerMsg.Contains("UQ_SlotReservations_Room_Date_Slot_Active", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Room double-booking conflict (BR-06): this room was already reserved for the selected date and time slot.", null);
                }
                if (innerMsg.Contains("UQ_SlotReservations_Teacher_Date_Slot_Active", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Teacher reservation conflict (BR-05): you already hold an active reservation for the selected date and time slot.", null);
                }

                return (false, "This released slot has already been reserved by another teacher (First-Come, First-Served).", null);
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _dbContext.ChangeTracker.Clear();
                _logger.LogError(ex, "Transaction failed creating reservation for schedule {ScheduleId}", request.OriginalScheduleId);
                return (false, "An unexpected error occurred while reserving the slot.", null);
            }
        });

        // Dispatch notifications and audit log ONLY after commit for newly created reservations
        if (result.Success && isNewlyCreated && createdReservation != null && reservedRoom != null && reservedSchedule != null)
        {
            await _notificationService.CreateNotificationAsync(
                teacher.UserId,
                "Slot reserved successfully",
                $"You reserved {reservedRoom.RoomNumber} on {request.ClassDate:yyyy-MM-dd} ({reservedSchedule.TimeSlot.StartTime:hh\\:mm}-{reservedSchedule.TimeSlot.EndTime:hh\\:mm}) for {targetOffering.Course?.CourseCode}.",
                "success",
                "Reservation",
                "SlotReservation",
                createdReservation.ReservationId.ToString(),
                ct);

            var studentUserIds = await _dbContext.CourseEnrollments
                .AsNoTracking()
                .Include(ce => ce.Student)
                .Where(ce => ce.OfferingId == request.TargetOfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
                .Select(ce => ce.Student.UserId)
                .ToListAsync(ct);

            if (studentUserIds.Any())
            {
                await _notificationService.CreateBulkNotificationsAsync(
                    studentUserIds,
                    "Makeup / Extra Class Scheduled",
                    $"An extra session for {targetOffering.Course?.CourseTitle} ({targetOffering.Course?.CourseCode}) is scheduled on {request.ClassDate:yyyy-MM-dd} ({reservedSchedule.TimeSlot.StartTime:hh\\:mm}-{reservedSchedule.TimeSlot.EndTime:hh\\:mm}) in {reservedRoom.RoomNumber} by {teacher.User.FullName}.",
                    "info",
                    "Schedule",
                    "SlotReservation",
                    createdReservation.ReservationId.ToString(),
                    ct);
            }

            await _auditService.LogEventAsync(
                teacher.UserId,
                teacher.User.FullName,
                "Teacher",
                "Slot reserved (FCFS)",
                "Reservation",
                "SlotReservation",
                createdReservation.ReservationId.ToString(),
                $"{reservedRoom.RoomNumber} on {request.ClassDate:yyyy-MM-dd}",
                $"Teacher reserved released slot for {targetOffering.Course?.CourseCode} ({request.Purpose})",
                ct);
        }

        // Persist conflict audit event outside the rolled-back transaction so it is never lost
        if (!result.Success && conflictAuditReason != null)
        {
            await _auditService.LogEventAsync(
                teacher.UserId,
                teacher.User.FullName,
                "Teacher",
                "Reservation blocked by conflict",
                "Reservation",
                "SlotReservation",
                null,
                conflictAuditTarget,
                conflictAuditReason,
                ct);
        }

        return result;
    }

    public async Task<(bool Success, string? Error)> CancelReservationAsync(
        int reservationId,
        int teacherUserId,
        CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.UserId == teacherUserId, ct);
        if (teacher == null)
            return (false, "Teacher profile not found.");

        var reservation = await _dbContext.SlotReservations
            .Include(sr => sr.Room)
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(sr => sr.ReservationId == reservationId, ct);

        if (reservation == null)
            return (false, "Reservation not found.");

        if (reservation.ReservingTeacherId != teacher.TeacherId)
            return (false, "You are not authorized to cancel another teacher's reservation.");

        if (reservation.ReservationStatus == "Cancelled")
            return (true, null); // Idempotent

        if (reservation.ReservationStatus == "Completed")
            return (false, "Completed reservations cannot be cancelled.");

        var nowUtc = _calendarService.GetCampusNowUtc();
        var campusNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone);
        var today = DateOnly.FromDateTime(campusNow);
        var nowTime = TimeOnly.FromDateTime(campusNow);
        if (reservation.ClassDate < today || (reservation.ClassDate == today && reservation.TimeSlot.StartTime <= nowTime))
        {
            return (false, "Cannot cancel a reservation for a past or already-started time slot.");
        }

        reservation.ReservationStatus = "Cancelled";
        reservation.CancelledAt = nowUtc;

        await _dbContext.SaveChangesAsync(ct);

        // Notify teacher
        await _notificationService.CreateNotificationAsync(
            teacher.UserId,
            "Reservation cancelled",
            $"Your reservation for {reservation.Room.RoomNumber} on {reservation.ClassDate:yyyy-MM-dd} has been cancelled. The slot has returned to available inventory.",
            "info",
            "Reservation",
            "SlotReservation",
            reservationId.ToString(),
            ct);

        // Notify students
        var studentUserIds = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Include(ce => ce.Student)
            .Where(ce => ce.OfferingId == reservation.TargetOfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
            .Select(ce => ce.Student.UserId)
            .ToListAsync(ct);

        if (studentUserIds.Any())
        {
            await _notificationService.CreateBulkNotificationsAsync(
                studentUserIds,
                "Makeup Class Cancelled",
                $"The scheduled makeup session for {reservation.TargetOffering?.Course?.CourseCode} in {reservation.Room.RoomNumber} on {reservation.ClassDate:yyyy-MM-dd} has been cancelled by instructor.",
                "warning",
                "Schedule",
                "SlotReservation",
                reservationId.ToString(),
                ct);
        }

        // Audit log
        await _auditService.LogEventAsync(
            teacher.UserId,
            teacher.User.FullName,
            "Teacher",
            "Reservation cancelled",
            "Reservation",
            "SlotReservation",
            reservationId.ToString(),
            $"{reservation.Room.RoomNumber} on {reservation.ClassDate:yyyy-MM-dd}",
            "Teacher cancelled active reservation; slot returned to inventory",
            ct);

        return (true, null);
    }

    public async Task<List<SlotReservationDto>> GetTeacherReservationsAsync(
        int teacherId,
        CancellationToken ct = default)
    {
        var reservations = await _dbContext.SlotReservations
            .AsNoTracking()
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.Room)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
            .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
            .Where(sr => sr.ReservingTeacherId == teacherId)
            .OrderByDescending(sr => sr.ClassDate)
            .ThenBy(sr => sr.TimeSlot.StartTime)
            .ToListAsync(ct);

        return reservations.Select(MapToDto).ToList();
    }

    public async Task<SlotReservationDto?> GetReservationByIdAsync(
        int reservationId,
        CancellationToken ct = default)
    {
        var reservation = await _dbContext.SlotReservations
            .AsNoTracking()
            .Include(sr => sr.TimeSlot)
            .Include(sr => sr.Room)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Course)
            .Include(sr => sr.TargetOffering).ThenInclude(to => to.Section)
            .Include(sr => sr.ReservingTeacher).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(sr => sr.ReservationId == reservationId, ct);

        return reservation == null ? null : MapToDto(reservation);
    }

    private static SlotReservationDto MapToDto(SlotReservation sr)
    {
        return new SlotReservationDto
        {
            ReservationId = sr.ReservationId,
            OriginalScheduleId = sr.OriginalScheduleId,
            ClassDate = sr.ClassDate,
            SlotNumber = sr.SlotNumber,
            SlotLabel = sr.TimeSlot?.Label ?? $"Slot {sr.SlotNumber}",
            StartTime = sr.TimeSlot?.StartTime ?? TimeOnly.MinValue,
            EndTime = sr.TimeSlot?.EndTime ?? TimeOnly.MinValue,
            RoomId = sr.RoomId,
            RoomNumber = sr.Room?.RoomNumber ?? string.Empty,
            Building = sr.Room?.Building ?? string.Empty,
            ReservingTeacherId = sr.ReservingTeacherId,
            ReservingTeacherName = sr.ReservingTeacher?.User?.FullName ?? string.Empty,
            TargetOfferingId = sr.TargetOfferingId,
            TargetCourseCode = sr.TargetOffering?.Course?.CourseCode ?? string.Empty,
            TargetCourseTitle = sr.TargetOffering?.Course?.CourseTitle ?? string.Empty,
            TargetSectionName = sr.TargetOffering?.Section?.SectionName ?? string.Empty,
            Purpose = sr.Purpose,
            ReservationStatus = sr.ReservationStatus,
            ReservedAt = sr.ReservedAt,
            CancelledAt = sr.CancelledAt
        };
    }

    private async Task<int> AcquireSlotReservationAppLockAsync(
        string resource,
        IDbContextTransaction tx,
        CancellationToken ct)
    {
        if (!_dbContext.Database.IsSqlServer())
        {
            return 0;
        }

        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(ct);
        }

        await using var cmd = connection.CreateCommand();
        cmd.Transaction = tx.GetDbTransaction();
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.CommandText = "sp_getapplock";

        var resourceParam = cmd.CreateParameter();
        resourceParam.ParameterName = "@Resource";
        resourceParam.DbType = DbType.String;
        resourceParam.Value = resource;
        cmd.Parameters.Add(resourceParam);

        var lockModeParam = cmd.CreateParameter();
        lockModeParam.ParameterName = "@LockMode";
        lockModeParam.DbType = DbType.String;
        lockModeParam.Value = "Exclusive";
        cmd.Parameters.Add(lockModeParam);

        var lockOwnerParam = cmd.CreateParameter();
        lockOwnerParam.ParameterName = "@LockOwner";
        lockOwnerParam.DbType = DbType.String;
        lockOwnerParam.Value = "Transaction";
        cmd.Parameters.Add(lockOwnerParam);

        var lockTimeoutParam = cmd.CreateParameter();
        lockTimeoutParam.ParameterName = "@LockTimeout";
        lockTimeoutParam.DbType = DbType.Int32;
        lockTimeoutParam.Value = 10000;
        cmd.Parameters.Add(lockTimeoutParam);

        var returnParam = cmd.CreateParameter();
        returnParam.ParameterName = "@ReturnValue";
        returnParam.DbType = DbType.Int32;
        returnParam.Direction = ParameterDirection.ReturnValue;
        cmd.Parameters.Add(returnParam);

        await cmd.ExecuteNonQueryAsync(ct);
        return returnParam.Value is int code ? code : -1;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sqlEx)
        {
            // Error 2601: Cannot insert duplicate key row in object with unique index
            // Error 2627: Violation of UNIQUE KEY constraint
            return sqlEx.Number is 2601 or 2627;
        }
        return false;
    }
}
