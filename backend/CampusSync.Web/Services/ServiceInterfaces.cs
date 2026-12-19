using CampusSync.Web.Models.Entities;
using CampusSync.Web.Models.Views;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IScheduleService
{
    Task<IEnumerable<TeacherTomorrowScheduleItem>> GetTeacherTomorrowScheduleAsync(int teacherId, CancellationToken ct = default);
    Task<IEnumerable<StudentTimetableItem>> GetStudentTimetableAsync(int studentId, CancellationToken ct = default);
    Task<bool> HasTeacherTimeConflictAsync(int teacherId, DateOnly classDate, byte slotNumber, CancellationToken ct = default);
    Task<bool> HasRoomConflictAsync(int roomId, DateOnly classDate, byte slotNumber, CancellationToken ct = default);
}



public interface IAuditService
{
    Task<IEnumerable<AuditLog>> GetRecentAuditLogsAsync(int count = 50, CancellationToken ct = default);
    Task<AuditLogPagedResultDto> GetAuditLogsPagedAsync(AuditLogFilterDto filter, CancellationToken ct = default);
    Task<int> PurgeAuditLogsOlderThanOneYearAsync(DateTime? customCutoff = null, CancellationToken ct = default);
    Task LogEventAsync(int? actorUserId, string actorName, string actorRole, string action, string category, string entityType, string? entityId, string? target, string? details, CancellationToken ct = default);
}

public interface ICourseService
{
    Task<IEnumerable<Course>> GetActiveCoursesAsync(CancellationToken ct = default);
    Task<IEnumerable<CourseOffering>> GetOfferingsBySectionAsync(int sectionId, CancellationToken ct = default);
}
