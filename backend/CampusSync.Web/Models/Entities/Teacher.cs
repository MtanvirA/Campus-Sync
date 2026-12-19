namespace CampusSync.Web.Models.Entities;

public class Teacher
{
    public int TeacherId { get; set; }
    public int UserId { get; set; }
    public int DepartmentId { get; set; }
    public string Designation { get; set; } = string.Empty;
    public string? LecturerInitials { get; set; }
    public string? OfficeRoom { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ApplicationUser User { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public ICollection<CourseOffering> PrimaryOfferings { get; set; } = new List<CourseOffering>();
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = new List<ClassSchedule>();
    public ICollection<ClassConfirmation> ClassConfirmations { get; set; } = new List<ClassConfirmation>();
    public ICollection<SlotReservation> SlotReservations { get; set; } = new List<SlotReservation>();
    public ICollection<Assignment> CreatedAssignments { get; set; } = new List<Assignment>();
    public ICollection<AssignmentExtension> GrantedExtensions { get; set; } = new List<AssignmentExtension>();
}
