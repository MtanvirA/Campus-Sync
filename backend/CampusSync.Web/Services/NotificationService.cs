using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Web.Services;

public class NotificationService : INotificationService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ILogger<NotificationService> _logger;

    private static readonly HashSet<string> ValidTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "info", "warning", "success", "danger"
    };

    private static readonly HashSet<string> ValidCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Schedule", "Reservation", "Notice", "Assignment", "Resource", "System"
    };

    public NotificationService(CampusSyncDbContext dbContext, ILogger<NotificationService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    private static string NormalizeType(string type)
    {
        if (string.IsNullOrWhiteSpace(type)) return "info";
        var lower = type.Trim().ToLowerInvariant();
        return ValidTypes.Contains(lower) ? lower : "info";
    }

    private static string NormalizeCategory(string category)
    {
        if (string.IsNullOrWhiteSpace(category)) return "Schedule";
        var trimmed = category.Trim();
        var match = ValidCategories.FirstOrDefault(c => string.Equals(c, trimmed, StringComparison.OrdinalIgnoreCase));
        return match ?? "Schedule";
    }

    public async Task<Notification> CreateNotificationAsync(
        int userId,
        string title,
        string message,
        string type = "info",
        string category = "Schedule",
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        CancellationToken ct = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? "Notification" : title.Trim(),
            Message = message.Trim(),
            Type = NormalizeType(type),
            Category = NormalizeCategory(category),
            RelatedEntityType = relatedEntityType?.Trim(),
            RelatedEntityId = relatedEntityId?.Trim(),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync(ct);
        return notification;
    }

    public async Task CreateBulkNotificationsAsync(
        IEnumerable<int> userIds,
        string title,
        string message,
        string type = "info",
        string category = "Schedule",
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        CancellationToken ct = default)
    {
        var distinctUserIds = userIds.Distinct().ToList();
        if (!distinctUserIds.Any()) return;

        var normalizedType = NormalizeType(type);
        var normalizedCat = NormalizeCategory(category);
        var now = DateTime.UtcNow;

        var notifications = distinctUserIds.Select(uId => new Notification
        {
            UserId = uId,
            Title = string.IsNullOrWhiteSpace(title) ? "Notification" : title.Trim(),
            Message = message.Trim(),
            Type = normalizedType,
            Category = normalizedCat,
            RelatedEntityType = relatedEntityType?.Trim(),
            RelatedEntityId = relatedEntityId?.Trim(),
            IsRead = false,
            CreatedAt = now
        }).ToList();

        _dbContext.Notifications.AddRange(notifications);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task<List<Notification>> GetUserNotificationsAsync(int userId, int limit = 50, CancellationToken ct = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, 200);
        return await _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(clampedLimit)
            .ToListAsync(ct);
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default)
    {
        return await _dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, ct);
    }

    public async Task<bool> MarkAsReadAsync(long notificationId, int userId, CancellationToken ct = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId, ct);

        if (notification == null) return false;

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> MarkAllAsReadAsync(int userId, CancellationToken ct = default)
    {
        var unread = await _dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        if (!unread.Any()) return 0;

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }

        await _dbContext.SaveChangesAsync(ct);
        return unread.Count;
    }
}
