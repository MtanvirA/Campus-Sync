using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IScheduleConfirmationService
{
    Task<TeacherNextTeachingDayViewModel> GetTeacherNextTeachingDayScheduleAsync(
        int teacherId,
        DateOnly? overrideDate = null,
        DateTime? currentUtc = null,
        CancellationToken ct = default);

    Task<(bool Success, string? Error)> ConfirmClassAsync(
        int scheduleId,
        int teacherUserId,
        DateOnly? overrideDate = null,
        string? remarks = null,
        DateTime? currentUtc = null,
        CancellationToken ct = default);

    Task<(bool Success, string? Error)> DeclineClassAsync(
        int scheduleId,
        int teacherUserId,
        string? remarks = null,
        DateOnly? overrideDate = null,
        DateTime? currentUtc = null,
        CancellationToken ct = default);
}
