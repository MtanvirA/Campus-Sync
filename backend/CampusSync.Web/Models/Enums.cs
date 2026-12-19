namespace CampusSync.Web.Models;

public enum UserRole
{
    admin,
    teacher,
    student,
    cr
}

public enum TeacherStatus
{
    Active,
    OnLeave,
    Retired
}

public enum StudentStatus
{
    Active,
    Inactive,
    Graduated,
    Suspended
}

public enum RoomType
{
    Classroom,
    Laboratory,
    StudySpace,
    Auditorium
}

public enum CourseType
{
    Theory,
    Sessional
}

public enum ConfirmationStatus
{
    Pending,
    Confirmed,
    Declined,
    AutoReleased
}

public enum ReservationStatus
{
    Pending,
    Reserved,
    Cancelled,
    Completed
}

public enum AudienceScope
{
    All,
    Department,
    Semester,
    Section
}

public enum NotificationType
{
    info,
    warning,
    success,
    danger
}

public enum AuditCategory
{
    Schedule,
    Reservation,
    Notice,
    Assignment,
    Resource,
    System,
    UserAdmin
}
