using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IConflictDetectionService
{
    Task<ConflictCheckResult> CheckTeacherConflictAsync(
        int teacherId,
        DateOnly classDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        int? excludeReservationId = null,
        CancellationToken ct = default);

    Task<ConflictCheckResult> CheckRoomConflictAsync(
        int roomId,
        DateOnly classDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        int? excludeReservationId = null,
        CancellationToken ct = default);

    Task<ConflictCheckResult> CheckAllConflictsAsync(
        int teacherId,
        int roomId,
        DateOnly classDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        int? excludeReservationId = null,
        CancellationToken ct = default);
}
