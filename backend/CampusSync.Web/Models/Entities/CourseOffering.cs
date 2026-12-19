namespace CampusSync.Web.Models.Entities;

public class CourseOffering
{
    public int OfferingId { get; set; }
    public int CourseId { get; set; }
    public int SemesterId { get; set; }
    public int SectionId { get; set; }
    public int PrimaryTeacherId { get; set; }
    public int MaxStudents { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Course Course { get; set; } = null!;
    public Semester Semester { get; set; } = null!;
    public Section Section { get; set; } = null!;
    public Teacher PrimaryTeacher { get; set; } = null!;
    public ICollection<CourseEnrollment> Enrollments { get; set; } = new List<CourseEnrollment>();
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = new List<ClassSchedule>();
    public ICollection<CourseResource> Resources { get; set; } = new List<CourseResource>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<SlotReservation> TargetedReservations { get; set; } = new List<SlotReservation>();
}
