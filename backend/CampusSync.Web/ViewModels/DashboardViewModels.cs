using CampusSync.Web.Models.Entities;

namespace CampusSync.Web.ViewModels;

#region Dashboard ViewModels

public class AdminDashboardViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Administrator";

    // Academic Master Metrics
    public int TotalUsers { get; set; }
    public int TotalTeachers { get; set; }
    public int ActiveTeachers { get; set; }
    public int TotalStudents { get; set; }
    public int ActiveStudents { get; set; }
    public int TotalCourses { get; set; }
    public int ActiveCourses { get; set; }
    public string? ActiveSemesterTitle { get; set; }
    public int? ActiveSemesterId { get; set; }
    public int TotalSections { get; set; }
    public int TotalRooms { get; set; }
    public int ActiveRooms { get; set; }
    public int TotalClassrooms { get; set; }
    public int TotalLaboratories { get; set; }
    public int TotalOfferings { get; set; }
    public int TotalEnrollments { get; set; }

    // Dynamic Operations KPIs
    public int TodayScheduledClassesCount { get; set; }
    public int NextTeachingDayScheduledCount { get; set; }
    public int PendingConfirmationsCount { get; set; }
    public int ConfirmedClassesCount { get; set; }
    public int ReleasedSlotsCount { get; set; }
    public int ActiveReservationsCount { get; set; }

    // Recent Audit Stream
    public IEnumerable<AuditLog> RecentAuditLogs { get; set; } = new List<AuditLog>();
}

public class TeacherDashboardViewModel
{
    public int UserId { get; set; }
    public int TeacherId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public int ActiveOfferingsCount { get; set; }

    // Operational KPIs
    public int PendingConfirmationsCount { get; set; }
    public int ConfirmedClassesCount { get; set; }
    public int AvailableReleasedSlotsCount { get; set; }
    public int TeacherReservationsCount { get; set; }
    public int UpcomingAssignmentsCount { get; set; }
    public int UnreadNotificationsCount { get; set; }

    // Dates & Status
    public string NextTeachingDayDate { get; set; } = string.Empty;
    public string NextTeachingDayName { get; set; } = string.Empty;
    public bool IsPastDeadline { get; set; }

    // Schedules
    public List<DashboardScheduleItemDto> TodayClasses { get; set; } = new();
    public List<DashboardScheduleItemDto> NextTeachingDayClasses { get; set; } = new();
}

public class StudentDashboardViewModel
{
    public int UserId { get; set; }
    public int StudentId { get; set; }
    public string StudentIdNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string Batch { get; set; } = string.Empty;
    public int EnrolledCoursesCount { get; set; }
    public int UnreadNotificationsCount { get; set; }

    // Schedules, Assignments & Notices
    public List<DashboardScheduleItemDto> TodaySchedule { get; set; } = new();
    public List<DashboardScheduleItemDto> UpcomingClasses { get; set; } = new();
    public List<AssignmentDto> UpcomingAssignments { get; set; } = new();
    public List<NoticeDto> RecentNotices { get; set; } = new();
}

public class CRDashboardViewModel
{
    public int UserId { get; set; }
    public int? StudentId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string Batch { get; set; } = string.Empty;
    public bool CanPublishNotice { get; set; } = true;
    public int UnreadNotificationsCount { get; set; }

    // Section Routines & Notices
    public List<DashboardScheduleItemDto> TodaySchedule { get; set; } = new();
    public List<DashboardScheduleItemDto> NextTeachingDaySchedule { get; set; } = new();
    public List<NoticeDto> RecentNotices { get; set; } = new();
}

public class DashboardScheduleItemDto
{
    public int ScheduleId { get; set; }
    public byte SlotNumber { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string StartTimeFormatted => StartTime.ToString("HH:mm");
    public string EndTimeFormatted => EndTime.ToString("HH:mm");
    public string TimeRange => $"{StartTimeFormatted} - {EndTimeFormatted}";
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Status { get; set; } = "Scheduled";
    public string ConfirmationStatus { get; set; } = "Pending";
    public bool IsReservation { get; set; }
}

#endregion

#region Reporting ViewModels

public class ScheduleUtilizationReportDto
{
    public int TotalConfiguredSlots { get; set; }
    public int TotalTheoreticalCapacitySlots { get; set; } // e.g. 5 days * 5 slots = 25 per section
    public double UtilizationPercentage { get; set; }
    public int ScheduledCount { get; set; }
    public int ConfirmedCount { get; set; }
    public int CancelledOrReleasedCount { get; set; }
    public Dictionary<string, int> DayOfWeekBreakdown { get; set; } = new();
}

public class RoomUtilizationReportDto
{
    public int TotalRooms { get; set; }
    public int ActiveRooms { get; set; }
    public double OverallUtilizationPercentage { get; set; }
    public List<RoomUtilizationItemDto> Rooms { get; set; } = new();
}

public class RoomUtilizationItemDto
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int ScheduledSlotsCount { get; set; }
    public int ReservationsCount { get; set; }
    public int TotalOccupiedSlots => ScheduledSlotsCount + ReservationsCount;
    public double UtilizationPercentage { get; set; }
}

public class ConfirmationRateReportDto
{
    public int TotalConfirmationsTracked { get; set; }
    public int ConfirmedCount { get; set; }
    public int DeclinedCount { get; set; }
    public int AutoReleasedCount { get; set; }
    public int StillPendingCount { get; set; }
    public double ConfirmationRatePercentage { get; set; }
    public double ReleaseRatePercentage { get; set; }
}

public class ReleasedSlotSummaryDto
{
    public int TotalReleasedSlots { get; set; }
    public int ReservedReleasedSlots { get; set; }
    public int AvailableReleasedSlots { get; set; }
    public double ReclaimPercentage { get; set; }
    public Dictionary<string, int> ReleaseReasonBreakdown { get; set; } = new();
}

public class CourseEnrollmentSummaryDto
{
    public int TotalCourses { get; set; }
    public int TotalOfferings { get; set; }
    public int TotalEnrollments { get; set; }
    public double AverageEnrollmentPerOffering { get; set; }
    public List<CourseEnrollmentItemDto> Offerings { get; set; } = new();
}

public class CourseEnrollmentItemDto
{
    public int OfferingId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public int EnrolledStudentsCount { get; set; }
    public int MaxStudents { get; set; }
    public double CapacityFillPercentage { get; set; }
}

public class SystemSummaryReportDto
{
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string ActiveSemester { get; set; } = "N/A";
    public int TotalUsers { get; set; }
    public int TotalStudents { get; set; }
    public int TotalTeachers { get; set; }
    public int TotalCourses { get; set; }
    public int TotalSections { get; set; }
    public int TotalRooms { get; set; }
    public int TotalRoutineSlots { get; set; }
    public int TotalReservations { get; set; }
    public double TeacherConfirmationRate { get; set; }
    public double RoomUtilizationRate { get; set; }
}

public class AuditLogFilterDto
{
    public string? Category { get; set; }
    public string? ActionType { get; set; }
    public int? ActorUserId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class AuditLogPagedResultDto
{
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public List<AuditLog> Items { get; set; } = new();
}

#endregion
