namespace CampusSync.Web.Models.Views;

public class AvailableReleasedSlot
{
    public int ConfirmationId { get; set; }
    public int ScheduleId { get; set; }
    public DateOnly ClassDate { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string TimeSlotLabel { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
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
    public string ReleaseReason { get; set; } = string.Empty;
    public DateTime Deadline { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public string? Remarks { get; set; }
}

public class TeacherTomorrowScheduleItem
{
    public int TeacherId { get; set; }
    public int TeacherUserId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string? LecturerInitials { get; set; }
    public int ScheduleId { get; set; }
    public DateOnly TomorrowDate { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string SlotLabel { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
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
    public DateTime ConfirmationDeadline { get; set; }
    public int IsPastDeadline { get; set; }
}

public class StudentTimetableItem
{
    public int StudentId { get; set; }
    public int StudentUserId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentIdNumber { get; set; } = string.Empty;
    public int SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public int SemesterId { get; set; }
    public byte SemesterNumber { get; set; }
    public string Batch { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string CourseType { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public int ScheduleId { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string TimeSlotLabel { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public int TeacherId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string? LecturerInitials { get; set; }
}

public class AdminDashboardKPIs
{
    public int TotalActiveUsers { get; set; }
    public int TotalActiveTeachers { get; set; }
    public int TotalActiveStudents { get; set; }
    public int TotalActiveCourses { get; set; }
    public int TotalAvailableRooms { get; set; }
    public int TotalWeeklySchedules { get; set; }
    public int TotalPendingConfirmations { get; set; }
    public int TotalConfirmedClasses { get; set; }
    public int TotalReleasedClasses { get; set; }
    public int TotalActiveReservations { get; set; }
}
