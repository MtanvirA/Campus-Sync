using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IAssignmentSubmissionService
{
    Task<(bool Success, string Message, AssignmentSubmissionDto? Submission)> SubmitAssignmentAsync(
        SubmitAssignmentRequest request,
        int userId,
        DateTime? submissionTimeUtc = null,
        CancellationToken ct = default);

    Task<AssignmentSubmissionDto?> GetStudentSubmissionAsync(int assignmentId, int userId, CancellationToken ct = default);

    Task<List<AssignmentSubmissionDto>> GetAllSubmissionsForAssignmentAsync(int assignmentId, int userId, CancellationToken ct = default);

    Task<(bool Success, string Message, AssignmentSubmissionDto? Submission)> GradeSubmissionAsync(
        GradeSubmissionRequest request,
        int userId,
        CancellationToken ct = default);

    Task<(bool Success, string Message, string? FilePath, string? ContentType, string? DownloadName)> GetSubmissionFileForDownloadAsync(
        int submissionId,
        int userId,
        CancellationToken ct = default);
}
