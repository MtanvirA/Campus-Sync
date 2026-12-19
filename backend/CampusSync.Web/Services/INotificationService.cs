using CampusSync.Web.Models.Entities;

namespace CampusSync.Web.Services;

public interface INotificationService
{
    Task<Notification> CreateNotificationAsync(
        int userId,
        string title,
        string message,
        string type = "info",
        string category = "Schedule",
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        CancellationToken ct = default);

    Task CreateBulkNotificationsAsync(
        IEnumerable<int> userIds,
        string title,
        string message,
        string type = "info",
        string category = "Schedule",
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        CancellationToken ct = default);

    Task<List<Notification>> GetUserNotificationsAsync(int userId, int limit = 50, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default);
    Task<bool> MarkAsReadAsync(long notificationId, int userId, CancellationToken ct = default);
    Task<int> MarkAllAsReadAsync(int userId, CancellationToken ct = default);
}
