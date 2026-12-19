namespace CampusSync.Web.ViewModels;

public class AdminIdDto
{
    public int Id { get; set; }
}

public class AdminUserCreateDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";
    public string Password { get; set; } = "CampusSync2026!#";
    public string? Initials { get; set; }
}

public class AdminAssignCrDto
{
    public int SectionId { get; set; }
    public int? StudentUserId { get; set; }
}

public class AdminEnrollmentCreateDto
{
    public int OfferingId { get; set; }
    public int StudentId { get; set; }
}

public class AdminScheduleCreateDto
{
    public int OfferingId { get; set; }
    public int RoomId { get; set; }
    public int TeacherId { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public string? Notes { get; set; }
}

public class AdminScheduleUpdateDto : AdminScheduleCreateDto
{
    public int ScheduleId { get; set; }
}

