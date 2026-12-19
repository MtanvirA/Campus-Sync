using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IDiscussionService
{
    Task<List<CourseDiscussionDto>> GetOfferingDiscussionsAsync(int offeringId, int userId, CancellationToken ct = default);
    Task<CourseDiscussionDto> CreateThreadAsync(CreateDiscussionThreadRequest request, int userId, CancellationToken ct = default);
    Task<CourseDiscussionDto> CreateReplyAsync(CreateDiscussionReplyRequest request, int userId, CancellationToken ct = default);
    Task<CourseDiscussionDto> HidePostAsync(int discussionId, string? reason, int userId, CancellationToken ct = default);
    Task<CourseDiscussionDto> RestorePostAsync(int discussionId, int userId, CancellationToken ct = default);
}
