using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface ICourseWorkspaceService
{
    Task<List<MyCourseItemDto>> GetMyCoursesAsync(int userId, CancellationToken ct = default);
    Task<CourseWorkspaceViewModel> GetCourseWorkspaceAsync(int offeringId, int userId, CancellationToken ct = default);
    Task<CourseWorkspaceViewModel> GetCourseDetailsAsync(int courseId, int userId, CancellationToken ct = default);
}
