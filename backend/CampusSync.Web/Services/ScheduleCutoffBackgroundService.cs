namespace CampusSync.Web.Services;

public class ScheduleCutoffBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScheduleCutoffBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

    public ScheduleCutoffBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ScheduleCutoffBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ScheduleCutoffBackgroundService started. Monitoring 9:00 PM confirmation cutoff.");

        // Execute recovery immediately on application startup
        await ProcessPendingCutoffsAsync(null, stoppingToken);

        using var timer = new PeriodicTimer(_checkInterval);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ProcessPendingCutoffsAsync(null, stoppingToken);
        }

        _logger.LogInformation("ScheduleCutoffBackgroundService is stopping.");
    }

    public async Task<List<CampusSync.Web.ViewModels.AutoReleaseResultViewModel>> ProcessPendingCutoffsAsync(
        DateTime? currentUtc = null,
        CancellationToken stoppingToken = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var releaseService = scope.ServiceProvider.GetRequiredService<IScheduleReleaseService>();

            var results = await releaseService.ProcessOverdueAndUpcomingReleasesAsync(currentUtc, stoppingToken);
            foreach (var result in results)
            {
                if (result.ReleasedCount > 0)
                {
                    _logger.LogInformation("Background cutoff released {Count} slots for {Date}", result.ReleasedCount, result.TargetDate);
                }
            }
            return results;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return new List<CampusSync.Web.ViewModels.AutoReleaseResultViewModel>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred in ScheduleCutoffBackgroundService while processing cutoffs.");
            return new List<CampusSync.Web.ViewModels.AutoReleaseResultViewModel>();
        }
    }
}
