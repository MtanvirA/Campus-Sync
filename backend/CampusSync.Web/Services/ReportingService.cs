using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class ReportingService : IReportingService
{
    private readonly CampusSyncDbContext _dbContext;

    public ReportingService(CampusSyncDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ScheduleUtilizationReportDto> GetScheduleUtilizationReportAsync(CancellationToken ct = default)
    {
        var schedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.CourseOffering)
            .Include(cs => cs.Confirmations)
            .Where(cs => cs.CourseOffering.IsActive)
            .ToListAsync(ct);

        var totalSections = await _dbContext.Sections.AsNoTracking().CountAsync(s => s.IsActive, ct);
        // PSTU model: 5 teaching days (Sun-Thu) * 5 periods/slots = 25 total potential periods per section
        var theoreticalCapacity = Math.Max(totalSections * 25, 1);

        var scheduledCount = schedules.Count;
        var confirmedCount = schedules.Count(s => s.Confirmations.Any(c => c.ConfirmationStatus == "Confirmed"));
        var cancelledCount = schedules.Count(s => s.Confirmations.Any(c => c.ConfirmationStatus == "Declined" || c.ConfirmationStatus == "AutoReleased"));

        var dayBreakdown = new Dictionary<string, int>
        {
            ["Sunday"] = schedules.Count(s => s.DayOfWeek == 1),
            ["Monday"] = schedules.Count(s => s.DayOfWeek == 2),
            ["Tuesday"] = schedules.Count(s => s.DayOfWeek == 3),
            ["Wednesday"] = schedules.Count(s => s.DayOfWeek == 4),
            ["Thursday"] = schedules.Count(s => s.DayOfWeek == 5)
        };

        var utilization = Math.Round(((double)scheduledCount / theoreticalCapacity) * 100, 2);

        return new ScheduleUtilizationReportDto
        {
            TotalConfiguredSlots = schedules.Count,
            TotalTheoreticalCapacitySlots = theoreticalCapacity,
            UtilizationPercentage = utilization,
            ScheduledCount = scheduledCount,
            ConfirmedCount = confirmedCount,
            CancelledOrReleasedCount = cancelledCount,
            DayOfWeekBreakdown = dayBreakdown
        };
    }

    public async Task<RoomUtilizationReportDto> GetRoomUtilizationReportAsync(CancellationToken ct = default)
    {
        var rooms = await _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.ClassSchedules)
            .Include(r => r.SlotReservations)
            .OrderBy(r => r.RoomNumber)
            .ToListAsync(ct);

        var activeRooms = rooms.Count(r => r.IsAvailable);
        // Theoretical room capacity = 5 teaching days * 5 periods/slots = 25 slots weekly per room
        const int maxWeeklySlotsPerRoom = 25;

        var items = rooms.Select(r =>
        {
            var scheduledCount = r.ClassSchedules.Count;
            var resCount = r.SlotReservations.Count(res => res.ReservationStatus == "Reserved");
            var totalOccupied = scheduledCount + resCount;
            var utilPct = Math.Round(((double)totalOccupied / maxWeeklySlotsPerRoom) * 100, 2);

            return new RoomUtilizationItemDto
            {
                RoomId = r.RoomId,
                RoomNumber = r.RoomNumber,
                Building = r.Building,
                Type = r.Type,
                Capacity = r.Capacity,
                ScheduledSlotsCount = scheduledCount,
                ReservationsCount = resCount,
                UtilizationPercentage = utilPct
            };
        }).ToList();

        var overallUtil = items.Any() ? Math.Round(items.Average(i => i.UtilizationPercentage), 2) : 0.0;

        return new RoomUtilizationReportDto
        {
            TotalRooms = rooms.Count,
            ActiveRooms = activeRooms,
            OverallUtilizationPercentage = overallUtil,
            Rooms = items
        };
    }

    public async Task<ConfirmationRateReportDto> GetTeacherConfirmationRateReportAsync(CancellationToken ct = default)
    {
        var confirmations = await _dbContext.ClassConfirmations
            .AsNoTracking()
            .ToListAsync(ct);

        var total = confirmations.Count;
        var confirmed = confirmations.Count(c => c.ConfirmationStatus == "Confirmed");
        var declined = confirmations.Count(c => c.ConfirmationStatus == "Declined");
        var autoReleased = confirmations.Count(c => c.ConfirmationStatus == "AutoReleased");
        var stillPending = confirmations.Count(c => c.ConfirmationStatus == "Pending");

        var confRate = total > 0 ? Math.Round(((double)confirmed / total) * 100, 2) : 100.0;
        var releaseRate = total > 0 ? Math.Round(((double)(declined + autoReleased) / total) * 100, 2) : 0.0;

        return new ConfirmationRateReportDto
        {
            TotalConfirmationsTracked = total,
            ConfirmedCount = confirmed,
            DeclinedCount = declined,
            AutoReleasedCount = autoReleased,
            StillPendingCount = stillPending,
            ConfirmationRatePercentage = confRate,
            ReleaseRatePercentage = releaseRate
        };
    }

    public async Task<ReleasedSlotSummaryDto> GetReleasedSlotsSummaryReportAsync(CancellationToken ct = default)
    {
        var releasedConfirmations = await _dbContext.ClassConfirmations
            .AsNoTracking()
            .Include(cc => cc.ClassSchedule).ThenInclude(cs => cs.AssociatedReservations)
            .Where(cc => cc.ConfirmationStatus == "Declined" || cc.ConfirmationStatus == "AutoReleased")
            .ToListAsync(ct);

        var totalReleased = releasedConfirmations.Count;
        var reserved = releasedConfirmations.Count(cc =>
            cc.ClassSchedule.AssociatedReservations.Any(r => r.ClassDate == cc.ClassDate && r.ReservationStatus == "Reserved"));
        var available = totalReleased - reserved;

        var reclaimPct = totalReleased > 0 ? Math.Round(((double)reserved / totalReleased) * 100, 2) : 0.0;

        var reasonBreakdown = releasedConfirmations
            .GroupBy(cc => cc.ConfirmationStatus)
            .ToDictionary(g => g.Key, g => g.Count());

        return new ReleasedSlotSummaryDto
        {
            TotalReleasedSlots = totalReleased,
            ReservedReleasedSlots = reserved,
            AvailableReleasedSlots = available,
            ReclaimPercentage = reclaimPct,
            ReleaseReasonBreakdown = reasonBreakdown
        };
    }

    public async Task<CourseEnrollmentSummaryDto> GetCourseEnrollmentSummaryReportAsync(CancellationToken ct = default)
    {
        var offerings = await _dbContext.CourseOfferings
            .AsNoTracking()
            .Include(co => co.Course)
            .Include(co => co.Section)
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Include(co => co.Enrollments)
            .Where(co => co.IsActive)
            .OrderBy(co => co.Course.CourseCode)
            .ToListAsync(ct);

        var totalCourses = await _dbContext.Courses.AsNoTracking().CountAsync(c => c.IsActive, ct);
        var totalEnrollments = offerings.Sum(co => co.Enrollments.Count(e => e.Status == "Enrolled"));

        var items = offerings.Select(co =>
        {
            var enrolledCount = co.Enrollments.Count(e => e.Status == "Enrolled");
            var maxStudents = Math.Max(co.MaxStudents, 1);
            var fillPct = Math.Round(((double)enrolledCount / maxStudents) * 100, 2);

            return new CourseEnrollmentItemDto
            {
                OfferingId = co.OfferingId,
                CourseCode = co.Course.CourseCode,
                CourseTitle = co.Course.CourseTitle,
                SectionName = co.Section.SectionName,
                TeacherName = co.PrimaryTeacher?.User?.FullName ?? "Instructor",
                EnrolledStudentsCount = enrolledCount,
                MaxStudents = co.MaxStudents,
                CapacityFillPercentage = fillPct
            };
        }).ToList();

        var avgEnrollment = items.Any() ? Math.Round(items.Average(i => i.EnrolledStudentsCount), 1) : 0.0;

        return new CourseEnrollmentSummaryDto
        {
            TotalCourses = totalCourses,
            TotalOfferings = offerings.Count,
            TotalEnrollments = totalEnrollments,
            AverageEnrollmentPerOffering = avgEnrollment,
            Offerings = items
        };
    }

    public async Task<SystemSummaryReportDto> GetSystemSummaryReportAsync(CancellationToken ct = default)
    {
        var activeSemester = await _dbContext.Semesters.AsNoTracking().FirstOrDefaultAsync(s => s.IsActive, ct);

        var totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(ct);
        var totalStudents = await _dbContext.Students.AsNoTracking().CountAsync(s => s.Status == "Active", ct);
        var totalTeachers = await _dbContext.Teachers.AsNoTracking().CountAsync(t => t.Status == "Active", ct);
        var totalCourses = await _dbContext.Courses.AsNoTracking().CountAsync(c => c.IsActive, ct);
        var totalSections = await _dbContext.Sections.AsNoTracking().CountAsync(s => s.IsActive, ct);
        var totalRooms = await _dbContext.Rooms.AsNoTracking().CountAsync(r => r.IsAvailable, ct);
        var totalRoutineSlots = await _dbContext.ClassSchedules.AsNoTracking().CountAsync(ct);
        var totalReservations = await _dbContext.SlotReservations.AsNoTracking().CountAsync(sr => sr.ReservationStatus == "Reserved", ct);

        var confReport = await GetTeacherConfirmationRateReportAsync(ct);
        var roomReport = await GetRoomUtilizationReportAsync(ct);

        return new SystemSummaryReportDto
        {
            GeneratedAt = DateTime.UtcNow,
            ActiveSemester = activeSemester != null ? $"{activeSemester.Title} ({activeSemester.Batch})" : "No active semester",
            TotalUsers = totalUsers,
            TotalStudents = totalStudents,
            TotalTeachers = totalTeachers,
            TotalCourses = totalCourses,
            TotalSections = totalSections,
            TotalRooms = totalRooms,
            TotalRoutineSlots = totalRoutineSlots,
            TotalReservations = totalReservations,
            TeacherConfirmationRate = confReport.ConfirmationRatePercentage,
            RoomUtilizationRate = roomReport.OverallUtilizationPercentage
        };
    }
}
