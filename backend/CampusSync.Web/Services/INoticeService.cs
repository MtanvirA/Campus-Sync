using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface INoticeService
{
    Task<List<NoticeDto>> GetVisibleNoticesAsync(int userId, string? scopeFilter = null, CancellationToken ct = default);
    Task<NoticeDto?> GetNoticeByIdAsync(int noticeId, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message, NoticeDto? Notice)> CreateNoticeAsync(CreateNoticeRequest request, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message)> DeactivateNoticeAsync(int noticeId, int userId, CancellationToken ct = default);
}
