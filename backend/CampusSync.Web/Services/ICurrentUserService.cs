namespace CampusSync.Web.Services;

public interface ICurrentUserService
{
    int? UserId { get; }
    string? Email { get; }
    string? FullName { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsInRole(string role);

    Task<int?> GetTeacherIdAsync(CancellationToken ct = default);
    Task<int?> GetStudentIdAsync(CancellationToken ct = default);
    Task<int?> GetClassRepresentativeSectionIdAsync(CancellationToken ct = default);
}
