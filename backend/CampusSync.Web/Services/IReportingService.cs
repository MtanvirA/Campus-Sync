using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IReportingService
{
    Task<ScheduleUtilizationReportDto> GetScheduleUtilizationReportAsync(CancellationToken ct = default);
    Task<RoomUtilizationReportDto> GetRoomUtilizationReportAsync(CancellationToken ct = default);
    Task<ConfirmationRateReportDto> GetTeacherConfirmationRateReportAsync(CancellationToken ct = default);
    Task<ReleasedSlotSummaryDto> GetReleasedSlotsSummaryReportAsync(CancellationToken ct = default);
    Task<CourseEnrollmentSummaryDto> GetCourseEnrollmentSummaryReportAsync(CancellationToken ct = default);
    Task<SystemSummaryReportDto> GetSystemSummaryReportAsync(CancellationToken ct = default);
}
