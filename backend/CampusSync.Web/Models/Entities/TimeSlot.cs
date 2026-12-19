namespace CampusSync.Web.Models.Entities;

public class TimeSlot
{
    public byte SlotNumber { get; set; }
    public string Label { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    // Navigation properties
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = new List<ClassSchedule>();
    public ICollection<SlotReservation> SlotReservations { get; set; } = new List<SlotReservation>();
}
