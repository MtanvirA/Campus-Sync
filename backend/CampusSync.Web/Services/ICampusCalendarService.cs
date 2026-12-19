using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface ICampusCalendarService
{
    TimeZoneInfo CampusTimeZone { get; }
    IReadOnlySet<DayOfWeek> TeachingDays { get; }
    DateTime GetCampusNow();
    DateTime GetCampusNowUtc();
    DateOnly GetCampusToday();
    DateOnly GetNextTeachingDate(DateOnly? fromDate = null);
    bool IsTeachingDay(DateOnly date);
    byte GetSqlDayOfWeek(DateOnly date);
    string GetDayName(DateOnly date);
    DateTime GetConfirmationDeadline(DateOnly targetTeachingDate);
    bool IsPastConfirmationDeadline(DateOnly targetTeachingDate, DateTime? currentUtc = null);
    DeadlineStatusViewModel GetDeadlineStatus(DateOnly targetTeachingDate, DateTime? currentUtc = null);
}
