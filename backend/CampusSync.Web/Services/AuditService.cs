using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class AuditService : IAuditService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ILogger<AuditService> _logger;

    public AuditService(CampusSyncDbContext dbContext, ILogger<AuditService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IEnumerable<AuditLog>> GetRecentAuditLogsAsync(int count = 50, CancellationToken ct = default)
    {
        return await _dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .ToListAsync(ct);
    }

    public async Task<AuditLogPagedResultDto> GetAuditLogsPagedAsync(AuditLogFilterDto filter, CancellationToken ct = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            query = query.Where(a => a.Category == filter.Category.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filter.ActionType))
        {
            query = query.Where(a => a.Action == filter.ActionType.Trim());
        }

        if (filter.ActorUserId.HasValue)
        {
            query = query.Where(a => a.ActorUserId == filter.ActorUserId.Value);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(a => a.Timestamp >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(a => a.Timestamp <= filter.ToDate.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 5, 100);

        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new AuditLogPagedResultDto
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            Items = items
        };
    }

    public async Task<int> PurgeAuditLogsOlderThanOneYearAsync(DateTime? customCutoff = null, CancellationToken ct = default)
    {
        // BR-15: Audit information must be retained for at least one academic year (365 days).
        // Destructive cleanup that deletes records younger than 365 days is strictly forbidden.
        var maxAllowedPurgeDate = DateTime.UtcNow.AddDays(-365);
        var effectiveCutoff = customCutoff ?? maxAllowedPurgeDate;

        if (effectiveCutoff > maxAllowedPurgeDate)
        {
            throw new InvalidOperationException($"BR-15 Violation: Cannot purge audit logs younger than one academic year (365 days). Requested: {effectiveCutoff:yyyy-MM-dd}, Max Permitted: {maxAllowedPurgeDate:yyyy-MM-dd}.");
        }

        var oldLogs = await _dbContext.AuditLogs
            .Where(a => a.Timestamp < effectiveCutoff)
            .ToListAsync(ct);

        if (!oldLogs.Any()) return 0;

        _dbContext.AuditLogs.RemoveRange(oldLogs);
        var deletedCount = await _dbContext.SaveChangesAsync(ct);
        return deletedCount;
    }

    public async Task LogEventAsync(
        int? actorUserId,
        string actorName,
        string actorRole,
        string action,
        string category,
        string entityType,
        string? entityId,
        string? target,
        string? details,
        CancellationToken ct = default)
    {
        try
        {
            var allowedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Schedule", "Reservation", "Notice", "Assignment", "Resource", "System", "User/Admin"
            };
            var validCategory = allowedCategories.Contains(category) ? category : "User/Admin";

            var audit = new AuditLog
            {
                ActorUserId = actorUserId,
                ActorName = string.IsNullOrWhiteSpace(actorName) ? "System" : actorName,
                ActorRole = string.IsNullOrWhiteSpace(actorRole) ? "System" : actorRole,
                Action = action,
                Category = validCategory,
                EntityType = entityType,
                EntityId = entityId,
                Target = target,
                Details = details,
                Timestamp = DateTime.UtcNow
            };

            _dbContext.AuditLogs.Add(audit);
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write audit log event: {Action} on {EntityType}", action, entityType);
        }
    }
}
