namespace CampusSync.Web.Models.Entities;

public class ClassConfirmation
{
    public int ConfirmationId { get; set; }
    public int ScheduleId { get; set; }
    public DateOnly ClassDate { get; set; }
    public int TeacherId { get; set; }
    public string ConfirmationStatus { get; set; } = "Pending";
    public DateTime Deadline { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ClassSchedule ClassSchedule { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
}
