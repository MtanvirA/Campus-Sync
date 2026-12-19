using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IDashboardService
{
    Task<AdminDashboardViewModel> GetAdminDashboardAsync(int userId, CancellationToken ct = default);
    Task<TeacherDashboardViewModel> GetTeacherDashboardAsync(int userId, CancellationToken ct = default);
    Task<StudentDashboardViewModel> GetStudentDashboardAsync(int userId, CancellationToken ct = default);
    Task<CRDashboardViewModel> GetCRDashboardAsync(int userId, CancellationToken ct = default);
}
