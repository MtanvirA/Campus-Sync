using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class ScheduleReleaseService : IScheduleReleaseService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICampusCalendarService _calendarService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly ILogger<ScheduleReleaseService> _logger;

    public ScheduleReleaseService(
        CampusSyncDbContext dbContext,
        ICampusCalendarService calendarService,
        INotificationService notificationService,
        IAuditService auditService,
        ILogger<ScheduleReleaseService> logger)
    {
        _dbContext = dbContext;
        _calendarService = calendarService;
        _notificationService = notificationService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AutoReleaseResultViewModel> ExecuteAutomaticReleaseAsync(
        DateOnly? targetDate = null,
        bool forceIgnoreDeadline = false,
        DateTime? currentUtc = null,
        CancellationToken ct = default)
    {
        var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
        var campusNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone);
        var today = DateOnly.FromDateTime(campusNow);
        var nextTeachingDate = _calendarService.GetNextTeachingDate(today);

        DateOnly targetTeachingDate;
        if (targetDate.HasValue)
        {
            targetTeachingDate = targetDate.Value;
        }
        else if (_calendarService.IsTeachingDay(today) && _calendarService.IsPastConfirmationDeadline(today, nowUtc) && !_calendarService.IsPastConfirmationDeadline(nextTeachingDate, nowUtc))
        {
            targetTeachingDate = today;
        }
        else
        {
            targetTeachingDate = nextTeachingDate;
        }

        var deadlinePassed = _calendarService.IsPastConfirmationDeadline(targetTeachingDate, nowUtc);

        if (!deadlinePassed && !forceIgnoreDeadline)
        {
            return new AutoReleaseResultViewModel
            {
                Success = false,
                ReleasedCount = 0,
                TargetDate = targetTeachingDate,
                Message = $"Confirmation deadline for {targetTeachingDate:yyyy-MM-dd} has not yet passed."
            };
        }

        var sqlDayOfWeek = _calendarService.GetSqlDayOfWeek(targetTeachingDate);
        var deadlineUtc = _calendarService.GetConfirmationDeadline(targetTeachingDate);
        var now = nowUtc;

        // Fast read-only precheck to avoid opening unnecessary write transactions on repeated 1-minute ticks
        var candidateScheduleIds = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Where(cs => cs.DayOfWeek == sqlDayOfWeek &&
                         cs.IsVerified &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .Select(cs => cs.ScheduleId)
            .ToListAsync(ct);

        if (!candidateScheduleIds.Any())
        {
            return new AutoReleaseResultViewModel
            {
                Success = true,
                ReleasedCount = 0,
                TargetDate = targetTeachingDate,
                Message = $"No pending unconfirmed slots found for {targetTeachingDate:yyyy-MM-dd}."
            };
        }

        var existingNonPendingCount = await _dbContext.ClassConfirmations
            .AsNoTracking()
            .CountAsync(c => candidateScheduleIds.Contains(c.ScheduleId) &&
                             c.ClassDate == targetTeachingDate &&
                             c.ConfirmationStatus != "Pending", ct);

        if (existingNonPendingCount >= candidateScheduleIds.Count)
        {
            return new AutoReleaseResultViewModel
            {
                Success = true,
                ReleasedCount = 0,
                TargetDate = targetTeachingDate,
                Message = $"No pending unconfirmed slots found for {targetTeachingDate:yyyy-MM-dd}."
            };
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                // Acquire a transaction-scoped SQL Server application lock so overlapping workers
                // or multiple app instances cannot release the same date concurrently (even on Pending rows).
                if (!await TryAcquireDateReleaseLockAsync(targetTeachingDate, ct))
                {
                    await tx.RollbackAsync(ct);
                    return new AutoReleaseResultViewModel
                    {
                        Success = true,
                        ReleasedCount = 0,
                        TargetDate = targetTeachingDate,
                        Message = $"Automatic release is already in progress for {targetTeachingDate:yyyy-MM-dd}."
                    };
                }

                // Fetch all active verified class schedules for this day of week with course and room
                var verifiedSchedules = await _dbContext.ClassSchedules
                    .AsNoTracking()
                    .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
                    .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
                    .Include(cs => cs.Room)
                    .Include(cs => cs.Teacher).ThenInclude(t => t.User)
                    .Where(cs => cs.DayOfWeek == sqlDayOfWeek &&
                                 cs.IsVerified &&
                                 cs.CourseOffering.IsActive &&
                                 cs.CourseOffering.Semester.IsActive)
                    .ToListAsync(ct);

                int releasedCount = 0;
                var affectedStudentUserIds = new HashSet<int>();
                var releasedDetails = new List<string>();

                foreach (var schedule in verifiedSchedules)
                {
                    var confirmation = await _dbContext.ClassConfirmations
                        .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == targetTeachingDate, ct);

                    // If already Confirmed or Declined or AutoReleased, skip (idempotent!)
                    if (confirmation != null && confirmation.ConfirmationStatus != "Pending")
                    {
                        continue;
                    }

                    if (confirmation != null)
                    {
                        confirmation.ConfirmationStatus = "AutoReleased";
                        confirmation.ConfirmedAt = now;
                        confirmation.Remarks = "Automatically released: 9:00 PM confirmation deadline expired.";
                    }
                    else
                    {
                        var autoConf = new ClassConfirmation
                        {
                            ScheduleId = schedule.ScheduleId,
                            ClassDate = targetTeachingDate,
                            TeacherId = schedule.TeacherId,
                            ConfirmationStatus = "AutoReleased",
                            Deadline = deadlineUtc,
                            ConfirmedAt = now,
                            Remarks = "Automatically released: 9:00 PM confirmation deadline expired.",
                            CreatedAt = now
                        };
                        _dbContext.ClassConfirmations.Add(autoConf);
                    }

                    releasedCount++;
                    var courseCode = schedule.CourseOffering?.Course?.CourseCode ?? "Class";
                    var roomNum = schedule.Room?.RoomNumber ?? "Room";
                    releasedDetails.Add($"{courseCode} in {roomNum}");

                    // Collect enrolled students to notify
                    var studentIds = await _dbContext.CourseEnrollments
                        .AsNoTracking()
                        .Include(ce => ce.Student)
                        .Where(ce => ce.OfferingId == schedule.OfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
                        .Select(ce => ce.Student.UserId)
                        .ToListAsync(ct);

                    foreach (var sId in studentIds)
                    {
                        affectedStudentUserIds.Add(sId);
                    }
                }

                if (releasedCount > 0)
                {
                    await _dbContext.SaveChangesAsync(ct);

                    // Notify affected students (BR-10)
                    if (affectedStudentUserIds.Any())
                    {
                        await _notificationService.CreateBulkNotificationsAsync(
                            affectedStudentUserIds,
                            "Class Cancelled / Released",
                            $"Unconfirmed scheduled classes for {targetTeachingDate:yyyy-MM-dd} have been automatically released after the 9:00 PM cutoff.",
                            "warning",
                            "Schedule",
                            "AutoRelease",
                            targetTeachingDate.ToString("yyyy-MM-dd"),
                            ct);
                    }

                    // Notify active teachers that slots are released
                    var teacherUserIds = await _dbContext.Teachers
                        .AsNoTracking()
                        .Where(t => t.Status == "Active")
                        .Select(t => t.UserId)
                        .ToListAsync(ct);

                    if (teacherUserIds.Any())
                    {
                        await _notificationService.CreateBulkNotificationsAsync(
                            teacherUserIds,
                            "Slots Released for Reservation",
                            $"{releasedCount} unconfirmed slot(s) for {targetTeachingDate:yyyy-MM-dd} have been released and are now available for reservation.",
                            "info",
                            "Reservation",
                            "AutoRelease",
                            targetTeachingDate.ToString("yyyy-MM-dd"),
                            ct);
                    }

                    // Audit logging (BR-15)
                    await _auditService.LogEventAsync(
                        null,
                        "Campus Sync System",
                        "System",
                        "Automatic slot release",
                        "System",
                        "ClassSchedule",
                        null,
                        $"{releasedCount} slot(s) on {targetTeachingDate:yyyy-MM-dd}",
                        $"Released {releasedCount} unconfirmed slots for {targetTeachingDate:yyyy-MM-dd}: {string.Join(", ", releasedDetails.Take(5))}",
                        ct);
                }

                await tx.CommitAsync(ct);

                _logger.LogInformation("Automatic release completed for {Date}: {Count} slots released.", targetTeachingDate, releasedCount);

                return new AutoReleaseResultViewModel
                {
                    Success = true,
                    ReleasedCount = releasedCount,
                    TargetDate = targetTeachingDate,
                    Message = releasedCount > 0
                        ? $"Successfully released {releasedCount} unconfirmed slot(s) for {targetTeachingDate:yyyy-MM-dd}."
                        : $"No pending unconfirmed slots found for {targetTeachingDate:yyyy-MM-dd}."
                };
            }
            catch (DbUpdateException dbEx) when (dbEx.InnerException is SqlException { Number: 2601 or 2627 })
            {
                await tx.RollbackAsync(ct);
                _dbContext.ChangeTracker.Clear();
                _logger.LogInformation(dbEx, "Concurrent automatic release already processed for {Date}. Returning idempotent result.", targetTeachingDate);
                return new AutoReleaseResultViewModel
                {
                    Success = true,
                    ReleasedCount = 0,
                    TargetDate = targetTeachingDate,
                    Message = $"Automatic release already completed concurrently for {targetTeachingDate:yyyy-MM-dd}."
                };
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Transaction failed executing automatic release for {Date}", targetTeachingDate);
                throw;
            }
        });
    }

    public async Task<List<AutoReleaseResultViewModel>> ProcessOverdueAndUpcomingReleasesAsync(
        DateTime? currentUtc = null,
        CancellationToken ct = default)
    {
        var results = new List<AutoReleaseResultViewModel>();
        var nowUtc = currentUtc ?? _calendarService.GetCampusNowUtc();
        var campusNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, _calendarService.CampusTimeZone);
        var today = DateOnly.FromDateTime(campusNow);

        var candidateDates = new SortedSet<DateOnly>();

        // 1. Recover any overdue Pending confirmation rows persisted before a restart/outage
        var overduePendingDates = await _dbContext.ClassConfirmations
            .AsNoTracking()
            .Where(c => c.ConfirmationStatus == "Pending" &&
                        c.Deadline <= nowUtc &&
                        c.ClassSchedule.IsVerified &&
                        c.ClassSchedule.CourseOffering.IsActive &&
                        c.ClassSchedule.CourseOffering.Semester.IsActive)
            .Select(c => c.ClassDate)
            .Distinct()
            .ToListAsync(ct);

        foreach (var overdueDate in overduePendingDates)
        {
            if (_calendarService.IsPastConfirmationDeadline(overdueDate, nowUtc))
            {
                candidateDates.Add(overdueDate);
            }
        }

        // 2. Recover today's schedule if today is an active teaching day whose confirmation deadline has passed
        if (_calendarService.IsTeachingDay(today) && _calendarService.IsPastConfirmationDeadline(today, nowUtc))
        {
            candidateDates.Add(today);
        }

        // 3. Process next teaching day if its cutoff has passed (e.g. at/after 9:00 PM BST)
        var nextTeachingDate = _calendarService.GetNextTeachingDate(today);
        if (_calendarService.IsPastConfirmationDeadline(nextTeachingDate, nowUtc))
        {
            candidateDates.Add(nextTeachingDate);
        }

        foreach (var date in candidateDates)
        {
            var res = await ExecuteAutomaticReleaseAsync(date, forceIgnoreDeadline: false, currentUtc: nowUtc, ct: ct);
            results.Add(res);
        }

        return results;
    }

    private async Task<bool> TryAcquireDateReleaseLockAsync(DateOnly targetDate, CancellationToken ct)
    {
        var conn = _dbContext.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        await using var cmd = conn.CreateCommand();
        cmd.Transaction = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        cmd.CommandText = @"
            DECLARE @res INT;
            EXEC @res = sp_getapplock
                @Resource = @resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 0;
            SELECT @res;";

        var param = cmd.CreateParameter();
        param.ParameterName = "@resource";
        param.DbType = DbType.String;
        param.Size = 128;
        param.Value = $"CampusSync:AutoRelease:{targetDate:yyyy-MM-dd}";
        cmd.Parameters.Add(param);

        var scalar = await cmd.ExecuteScalarAsync(ct);
        var lockCode = scalar is int i ? i : Convert.ToInt32(scalar);
        return lockCode >= 0;
    }
}
