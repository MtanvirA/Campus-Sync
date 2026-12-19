namespace CampusSync.Web.Models.Entities;

public class ClassSchedule
{
    public int ScheduleId { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public byte SlotNumber { get; set; }
    public int OfferingId { get; set; }
    public int RoomId { get; set; }
    public int TeacherId { get; set; }
    public int? SecondaryTeacherId { get; set; }
    public string? ClassGroup { get; set; }
    public string? SourceRoomLabel { get; set; }
    public string? SourceTeacherAbbreviation { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public bool IsVerified { get; set; } = true;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public TimeSlot TimeSlot { get; set; } = null!;
    public CourseOffering CourseOffering { get; set; } = null!;
    public Room Room { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public Teacher? SecondaryTeacher { get; set; }
    public ICollection<ClassConfirmation> Confirmations { get; set; } = new List<ClassConfirmation>();
    public ICollection<SlotReservation> AssociatedReservations { get; set; } = new List<SlotReservation>();
}
