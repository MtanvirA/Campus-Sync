using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class CampusCalendarService : ICampusCalendarService
{
    private static readonly DayOfWeek[] DefaultTeachingDays =
    [
        DayOfWeek.Sunday,
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday
    ];

    private readonly TimeZoneInfo _campusTimeZone;
    private readonly TimeProvider _timeProvider;
    private readonly HashSet<DayOfWeek> _teachingDays;

    public CampusCalendarService(IConfiguration? configuration = null, TimeProvider? timeProvider = null)
    {
        var configuredTz = configuration?["CampusSync:TimeZone"] ?? "Asia/Dhaka";
        _campusTimeZone = ResolveTimeZone(configuredTz);
        _timeProvider = timeProvider ?? TimeProvider.System;
        _teachingDays = ResolveTeachingDays(configuration);
    }

    public TimeZoneInfo CampusTimeZone => _campusTimeZone;
    public IReadOnlySet<DayOfWeek> TeachingDays => _teachingDays;

    private static HashSet<DayOfWeek> ResolveTeachingDays(IConfiguration? configuration)
    {
        var configured = configuration?
            .GetSection("CampusSync:TeachingDays")
            .GetChildren()
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .ToList();

        if (configured != null && configured.Count > 0)
        {
            var parsed = new HashSet<DayOfWeek>();
            foreach (var entry in configured)
            {
                if (Enum.TryParse<DayOfWeek>(entry!.Trim(), ignoreCase: true, out var dow))
                {
                    parsed.Add(dow);
                }
            }

            if (parsed.Count > 0)
            {
                return parsed;
            }
        }

        return new HashSet<DayOfWeek>(DefaultTeachingDays);
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            // Linux/macOS standard IANA fallback for Bangladesh Standard Time
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
            }
            catch
            {
                // Fallback fixed UTC+6
                return TimeZoneInfo.CreateCustomTimeZone("BST_Custom", TimeSpan.FromHours(6), "Bangladesh Standard Time", "Bangladesh Standard Time");
            }
        }
        catch
        {
            return TimeZoneInfo.CreateCustomTimeZone("BST_Custom", TimeSpan.FromHours(6), "Bangladesh Standard Time", "Bangladesh Standard Time");
        }
    }

    public DateTime GetCampusNow()
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        return TimeZoneInfo.ConvertTimeFromUtc(utcNow, _campusTimeZone);
    }

    public DateTime GetCampusNowUtc() => _timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly GetCampusToday()
    {
        var campusNow = GetCampusNow();
        return DateOnly.FromDateTime(campusNow);
    }

    public bool IsTeachingDay(DateOnly date)
    {
        // Authoritative PSTU CSE academic pattern (configurable via CampusSync:TeachingDays;
        // defaults to Sunday-Thursday per seeded routine and CampusSync policy).
        return _teachingDays.Contains(date.DayOfWeek);
    }

    public byte GetSqlDayOfWeek(DateOnly date)
    {
        // In SQL Server @@DATEFIRST = 7 (default US English):
        // 1=Sunday, 2=Monday, 3=Tuesday, 4=Wednesday, 5=Thursday, 6=Friday, 7=Saturday
        return date.DayOfWeek switch
        {
            DayOfWeek.Sunday => 1,
            DayOfWeek.Monday => 2,
            DayOfWeek.Tuesday => 3,
            DayOfWeek.Wednesday => 4,
            DayOfWeek.Thursday => 5,
            DayOfWeek.Friday => 6,
            DayOfWeek.Saturday => 7,
            _ => 1
        };
    }

    public string GetDayName(DateOnly date) => date.DayOfWeek.ToString();

    public DateOnly GetNextTeachingDate(DateOnly? fromDate = null)
    {
        var current = fromDate ?? GetCampusToday();
        var next = current.AddDays(1);

        while (!IsTeachingDay(next))
        {
            next = next.AddDays(1);
        }

        return next;
    }

    public DateTime GetConfirmationDeadline(DateOnly targetTeachingDate)
    {
        // BR-01: Every teacher must confirm or decline each scheduled class for the following teaching day before 9 PM.
        // The confirmation deadline is 9:00 PM (21:00:00) on the day preceding the target teaching date in Campus Time.
        var deadlineDay = targetTeachingDate.AddDays(-1);
        var deadlineLocal = new DateTime(deadlineDay.Year, deadlineDay.Month, deadlineDay.Day, 21, 0, 0, DateTimeKind.Unspecified);
        
        // Convert to UTC
        return TimeZoneInfo.ConvertTimeToUtc(deadlineLocal, _campusTimeZone);
    }

    public bool IsPastConfirmationDeadline(DateOnly targetTeachingDate, DateTime? currentUtc = null)
    {
        var nowUtc = currentUtc ?? _timeProvider.GetUtcNow().UtcDateTime;
        var deadlineUtc = GetConfirmationDeadline(targetTeachingDate);
        return nowUtc >= deadlineUtc;
    }

    public DeadlineStatusViewModel GetDeadlineStatus(DateOnly targetTeachingDate, DateTime? currentUtc = null)
    {
        var nowUtc = currentUtc ?? _timeProvider.GetUtcNow().UtcDateTime;
        var deadlineUtc = GetConfirmationDeadline(targetTeachingDate);
        var deadlineLocal = TimeZoneInfo.ConvertTimeFromUtc(deadlineUtc, _campusTimeZone);

        var isPassed = nowUtc >= deadlineUtc;
        var remaining = isPassed ? TimeSpan.Zero : (deadlineUtc - nowUtc);

        var hours = (int)remaining.TotalHours;
        var minutes = remaining.Minutes;
        var seconds = remaining.Seconds;

        var formattedCountdown = isPassed
            ? "Confirmation Closed (9:00 PM passed)"
            : $"{hours:D2}:{minutes:D2}:{seconds:D2} left";

        return new DeadlineStatusViewModel
        {
            DeadlineTime = "9:00 PM",
            CampusTimezone = $"{_campusTimeZone.DisplayName} (UTC+6)",
            DeadlineUtc = deadlineUtc,
            DeadlineCampusTime = deadlineLocal,
            IsPassed = isPassed,
            HoursRemaining = hours,
            MinutesRemaining = minutes,
            SecondsRemaining = seconds,
            FormattedCountdown = formattedCountdown,
            TargetTeachingDate = targetTeachingDate,
            TargetDayName = targetTeachingDate.DayOfWeek.ToString()
        };
    }
}
