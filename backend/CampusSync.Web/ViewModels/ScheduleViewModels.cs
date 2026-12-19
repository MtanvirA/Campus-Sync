using System.ComponentModel.DataAnnotations;

namespace CampusSync.Web.ViewModels;

public class DeadlineStatusViewModel
{
    public string DeadlineTime { get; set; } = "9:00 PM";
    public string CampusTimezone { get; set; } = "Bangladesh Standard Time (UTC+6)";
    public DateTime DeadlineUtc { get; set; }
    public DateTime DeadlineCampusTime { get; set; }
    public bool IsPassed { get; set; }
    public int HoursRemaining { get; set; }
    public int MinutesRemaining { get; set; }
    public int SecondsRemaining { get; set; }
    public string FormattedCountdown { get; set; } = string.Empty;
    public DateOnly TargetTeachingDate { get; set; }
    public string TargetDayName { get; set; } = string.Empty;
}

public class TeacherNextTeachingDayViewModel
{
    public int TeacherId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string TeacherEmail { get; set; } = string.Empty;
    public string? LecturerInitials { get; set; }
    public DateOnly TodayDate { get; set; }
    public string TodayDayName { get; set; } = string.Empty;
    public DateOnly NextTeachingDate { get; set; }
    public string NextTeachingDayName { get; set; } = string.Empty;
    public DeadlineStatusViewModel DeadlineStatus { get; set; } = new();
    public int TotalClasses { get; set; }
    public int PendingCount { get; set; }
    public int ConfirmedCount { get; set; }
    public int DeclinedCount { get; set; }
    public int AutoReleasedCount { get; set; }
    public List<TeacherScheduleItemViewModel> Classes { get; set; } = new();
}

public class TeacherScheduleItemViewModel
{
    public int ScheduleId { get; set; }
    public DateOnly ClassDate { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string SlotLabel { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string FormattedTime => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    public int OfferingId { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string CourseType { get; set; } = string.Empty;
    public int SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public string ConfirmationStatus { get; set; } = "Pending";
    public DateTime? ConfirmedAt { get; set; }
    public DateTime Deadline { get; set; }
    public bool IsPastDeadline { get; set; }
    public string? Remarks { get; set; }
}

public class ConfirmClassRequest
{
    [Required]
    public int ScheduleId { get; set; }
    public DateOnly? ClassDate { get; set; }
    public string? Remarks { get; set; }
}

public class DeclineClassRequest
{
    [Required]
    public int ScheduleId { get; set; }
    public DateOnly? ClassDate { get; set; }
    [MaxLength(500)]
    public string? Remarks { get; set; }
}

public class AutoReleaseResultViewModel
{
    public bool Success { get; set; }
    public int ReleasedCount { get; set; }
    public DateOnly TargetDate { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AvailableReleasedSlotDto
{
    public int ConfirmationId { get; set; }
    public int ScheduleId { get; set; }
    public DateOnly ClassDate { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string SlotLabel { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string FormattedTime => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public int RoomCapacity { get; set; }
    public int CourseId { get; set; }
    public string OriginalCourseCode { get; set; } = string.Empty;
    public string OriginalCourseTitle { get; set; } = string.Empty;
    public int OriginalSectionId { get; set; }
    public string OriginalSectionName { get; set; } = string.Empty;
    public int OriginalTeacherId { get; set; }
    public string OriginalTeacherName { get; set; } = string.Empty;
    public string? OriginalTeacherInitials { get; set; }
    public string ReleaseReason { get; set; } = string.Empty; // 'Declined' or 'AutoReleased'
    public DateTime? ReleasedAt { get; set; }
    public string? Remarks { get; set; }
    public string ReservationStatus { get; set; } = "Available"; // Available until reserved
}

public class ConflictCheckRequest
{
    [Required]
    public DateOnly ClassDate { get; set; }
    [Required]
    public TimeOnly StartTime { get; set; }
    [Required]
    public TimeOnly EndTime { get; set; }
    public int? RoomId { get; set; }
    public int? ReservingTeacherId { get; set; }
    public int? ExcludeScheduleId { get; set; }
    public int? ExcludeReservationId { get; set; }
}

public class ConflictCheckResult
{
    public bool HasConflict { get; set; }
    public string? ConflictType { get; set; } // 'teacher', 'room', or null
    public string? ConflictReason { get; set; }
    public bool Valid => !HasConflict;
}

public class CreateReservationRequest
{
    [Required]
    public int OriginalScheduleId { get; set; }

    [Required]
    public DateOnly ClassDate { get; set; }

    [Required]
    public int TargetOfferingId { get; set; }

    [Required]
    [MaxLength(500)]
    public string Purpose { get; set; } = string.Empty;

    public int? CustomRoomId { get; set; }
}

public class SlotReservationDto
{
    public int ReservationId { get; set; }
    public int OriginalScheduleId { get; set; }
    public DateOnly ClassDate { get; set; }
    public byte SlotNumber { get; set; }
    public string SlotLabel { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string FormattedTime => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public int ReservingTeacherId { get; set; }
    public string ReservingTeacherName { get; set; } = string.Empty;
    public int TargetOfferingId { get; set; }
    public string TargetCourseCode { get; set; } = string.Empty;
    public string TargetCourseTitle { get; set; } = string.Empty;
    public string TargetSectionName { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string ReservationStatus { get; set; } = "Reserved";
    public DateTime ReservedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}

public class NotificationViewModel
{
    public long NotificationId { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "info";
    public string Category { get; set; } = "Schedule";
    public string? RelatedEntityType { get; set; }
    public string? RelatedEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedAtDhaka { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public string? TargetUrl { get; set; }
}
