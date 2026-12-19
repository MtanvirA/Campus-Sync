namespace CampusSync.Web.Models.Entities;

public class SlotReservation
{
    public int ReservationId { get; set; }
    public int OriginalScheduleId { get; set; }
    public DateOnly ClassDate { get; set; }
    public byte SlotNumber { get; set; }
    public int RoomId { get; set; }
    public int ReservingTeacherId { get; set; }
    public int TargetOfferingId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string ReservationStatus { get; set; } = "Reserved";
    public DateTime ReservedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }

    // Navigation properties
    public ClassSchedule OriginalSchedule { get; set; } = null!;
    public TimeSlot TimeSlot { get; set; } = null!;
    public Room Room { get; set; } = null!;
    public Teacher ReservingTeacher { get; set; } = null!;
    public CourseOffering TargetOffering { get; set; } = null!;
}
