namespace CampusSync.Web.ViewModels;

public class DatabaseStatusViewModel
{
    public bool IsConnected { get; set; }
    public string DatabaseName { get; set; } = "CampusSyncDB";
    public string ServerVersion { get; set; } = string.Empty;
    public string EnvironmentName { get; set; } = "Development";
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;

    // Harmless entity counts confirming read ability
    public int ActiveUserCount { get; set; }
    public int ActiveTeacherCount { get; set; }
    public int ActiveStudentCount { get; set; }
    public int ActiveCourseCount { get; set; }
    public int AvailableRoomCount { get; set; }
    public int MasterRoutineCount { get; set; }
    public int TotalAuditLogs { get; set; }

    public string? DiagnosticMessage { get; set; }
}
