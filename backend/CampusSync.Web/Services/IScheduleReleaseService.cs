using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IScheduleReleaseService
{
    Task<AutoReleaseResultViewModel> ExecuteAutomaticReleaseAsync(
        DateOnly? targetDate = null,
        bool forceIgnoreDeadline = false,
        DateTime? currentUtc = null,
        CancellationToken ct = default);

    Task<List<AutoReleaseResultViewModel>> ProcessOverdueAndUpcomingReleasesAsync(
        DateTime? currentUtc = null,
        CancellationToken ct = default);
}
