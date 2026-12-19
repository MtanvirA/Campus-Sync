using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IAssignmentService
{
    Task<List<AssignmentDto>> GetOfferingAssignmentsAsync(int offeringId, int userId, CancellationToken ct = default);
    Task<AssignmentDto?> GetAssignmentByIdAsync(int assignmentId, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message, AssignmentDto? Assignment)> CreateAssignmentAsync(CreateAssignmentRequest request, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message, AssignmentDto? Assignment)> UpdateAssignmentAsync(int assignmentId, string title, string? description, DateTime deadline, decimal maxMarks, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message)> GrantExtensionAsync(GrantExtensionRequest request, int userId, CancellationToken ct = default);
    Task<List<EligibleExtensionStudentDto>> GetEligibleExtensionStudentsAsync(int assignmentId, int userId, CancellationToken ct = default);
}
