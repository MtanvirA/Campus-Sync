namespace CampusSync.Web.Models.Entities;

public class CourseEnrollment
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public int OfferingId { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Enrolled";

    // Navigation properties
    public Student Student { get; set; } = null!;
    public CourseOffering CourseOffering { get; set; } = null!;
}
