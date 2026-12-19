namespace CampusSync.Web.Services;

public interface ICourseAccessService
{
    Task<bool> CanUserAccessOfferingAsync(int userId, int offeringId, CancellationToken ct = default);
    Task<bool> CanUserManageOfferingAsync(int userId, int offeringId, CancellationToken ct = default);
    Task<bool> CanStudentAccessOfferingAsync(int studentId, int offeringId, CancellationToken ct = default);
    Task<bool> CanStudentAccessCourseAsync(int studentId, int courseId, CancellationToken ct = default);
    Task<bool> CanTeacherManageOfferingAsync(int teacherId, int offeringId, CancellationToken ct = default);
    Task<bool> IsUserCrForSectionAsync(int userId, int sectionId, CancellationToken ct = default);
    Task<int?> GetCrRepresentedSectionIdAsync(int userId, CancellationToken ct = default);
    Task<List<int>> GetAccessibleOfferingIdsForUserAsync(int userId, CancellationToken ct = default);
}
