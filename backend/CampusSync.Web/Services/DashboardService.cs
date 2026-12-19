using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class DashboardService : IDashboardService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICampusCalendarService _calendarService;
    private readonly INotificationService _notificationService;
    private readonly INoticeService _noticeService;
    private readonly IAssignmentService _assignmentService;

    public DashboardService(
        CampusSyncDbContext dbContext,
        ICampusCalendarService calendarService,
        INotificationService notificationService,
        INoticeService noticeService,
        IAssignmentService assignmentService)
    {
        _dbContext = dbContext;
        _calendarService = calendarService;
        _notificationService = notificationService;
        _noticeService = noticeService;
        _assignmentService = assignmentService;
    }

    public async Task<AdminDashboardViewModel> GetAdminDashboardAsync(int userId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        var activeSemester = await _dbContext.Semesters.AsNoTracking().FirstOrDefaultAsync(s => s.IsActive, ct);

        var today = _calendarService.GetCampusToday();
        var todayDow = _calendarService.GetSqlDayOfWeek(today);

        var nextTeachingDate = _calendarService.GetNextTeachingDate();
        var nextDow = _calendarService.GetSqlDayOfWeek(nextTeachingDate);

        // Academic master counts
        var totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(ct);
        var totalTeachers = await _dbContext.Teachers.AsNoTracking().CountAsync(ct);
        var activeTeachers = await _dbContext.Teachers.AsNoTracking().CountAsync(t => t.Status == "Active", ct);
        var totalStudents = await _dbContext.Students.AsNoTracking().CountAsync(ct);
        var activeStudents = await _dbContext.Students.AsNoTracking().CountAsync(s => s.Status == "Active", ct);
        var totalCourses = await _dbContext.Courses.AsNoTracking().CountAsync(ct);
        var activeCourses = await _dbContext.Courses.AsNoTracking().CountAsync(c => c.IsActive, ct);
        var totalSections = await _dbContext.Sections.AsNoTracking().CountAsync(ct);
        var totalRooms = await _dbContext.Rooms.AsNoTracking().CountAsync(ct);
        var activeRooms = await _dbContext.Rooms.AsNoTracking().CountAsync(r => r.IsAvailable, ct);
        var classrooms = await _dbContext.Rooms.AsNoTracking().CountAsync(r => r.Type == "Classroom", ct);
        var labs = await _dbContext.Rooms.AsNoTracking().CountAsync(r => r.Type == "Laboratory", ct);
        var totalOfferings = await _dbContext.CourseOfferings.AsNoTracking().CountAsync(co => co.IsActive, ct);
        var totalEnrollments = await _dbContext.CourseEnrollments.AsNoTracking().CountAsync(ct);

        // Scheduling & confirmation counts
        var todayScheduled = await _dbContext.ClassSchedules.AsNoTracking()
            .CountAsync(cs => cs.DayOfWeek == todayDow && cs.CourseOffering.IsActive, ct);

        var nextTeachingScheduled = await _dbContext.ClassSchedules.AsNoTracking()
            .CountAsync(cs => cs.DayOfWeek == nextDow && cs.CourseOffering.IsActive, ct);

        var pendingConfirmations = await _dbContext.ClassConfirmations.AsNoTracking()
            .CountAsync(cc => cc.ClassDate == nextTeachingDate && cc.ConfirmationStatus == "Pending", ct);

        var confirmedClasses = await _dbContext.ClassConfirmations.AsNoTracking()
            .CountAsync(cc => cc.ClassDate == nextTeachingDate && cc.ConfirmationStatus == "Confirmed", ct);

        var releasedSlots = await _dbContext.ClassConfirmations.AsNoTracking()
            .CountAsync(cc => cc.ClassDate == nextTeachingDate && (cc.ConfirmationStatus == "Declined" || cc.ConfirmationStatus == "AutoReleased"), ct);

        var activeReservations = await _dbContext.SlotReservations.AsNoTracking()
            .CountAsync(sr => sr.ReservationStatus == "Reserved", ct);

        var recentAuditLogs = await _dbContext.AuditLogs.AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(10)
            .ToListAsync(ct);

        return new AdminDashboardViewModel
        {
            UserId = userId,
            FullName = user?.FullName ?? "Administrator",
            Email = user?.Email ?? string.Empty,
            Role = "Administrator",
            TotalUsers = totalUsers,
            TotalTeachers = totalTeachers,
            ActiveTeachers = activeTeachers,
            TotalStudents = totalStudents,
            ActiveStudents = activeStudents,
            TotalCourses = totalCourses,
            ActiveCourses = activeCourses,
            ActiveSemesterTitle = activeSemester != null ? $"{activeSemester.Title} ({activeSemester.Batch})" : "No active semester",
            ActiveSemesterId = activeSemester?.SemesterId,
            TotalSections = totalSections,
            TotalRooms = totalRooms,
            ActiveRooms = activeRooms,
            TotalClassrooms = classrooms,
            TotalLaboratories = labs,
            TotalOfferings = totalOfferings,
            TotalEnrollments = totalEnrollments,
            TodayScheduledClassesCount = todayScheduled,
            NextTeachingDayScheduledCount = nextTeachingScheduled,
            PendingConfirmationsCount = pendingConfirmations,
            ConfirmedClassesCount = confirmedClasses,
            ReleasedSlotsCount = releasedSlots,
            ActiveReservationsCount = activeReservations,
            RecentAuditLogs = recentAuditLogs
        };
    }

    public async Task<TeacherDashboardViewModel> GetTeacherDashboardAsync(int userId, CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .Include(t => t.Department)
            .Include(t => t.PrimaryOfferings)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.UserId == userId, ct);

        if (teacher == null)
        {
            throw new KeyNotFoundException($"Teacher profile not found for user ID {userId}.");
        }

        var today = _calendarService.GetCampusToday();
        var todayDow = _calendarService.GetSqlDayOfWeek(today);

        var nextTeachingDate = _calendarService.GetNextTeachingDate();
        var nextDow = _calendarService.GetSqlDayOfWeek(nextTeachingDate);

        var deadlineStatus = _calendarService.GetDeadlineStatus(nextTeachingDate);

        // Fetch Today's Classes
        var todaySchedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Where(cs => cs.TeacherId == teacher.TeacherId && cs.DayOfWeek == todayDow && cs.CourseOffering.IsActive)
            .OrderBy(cs => cs.TimeSlot.SlotNumber)
            .Select(cs => new DashboardScheduleItemDto
            {
                ScheduleId = cs.ScheduleId,
                SlotNumber = cs.SlotNumber,
                StartTime = cs.TimeSlot.StartTime,
                EndTime = cs.TimeSlot.EndTime,
                CourseCode = cs.CourseOffering.Course.CourseCode,
                CourseTitle = cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                RoomNumber = cs.Room.RoomNumber,
                Building = cs.Room.Building,
                TeacherName = teacher.User.FullName ?? "Instructor",
                Status = "Scheduled",
                ConfirmationStatus = "Confirmed"
            })
            .ToListAsync(ct);

        // Fetch Next Teaching Day Classes
        var nextDaySchedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Confirmations)
            .Where(cs => cs.TeacherId == teacher.TeacherId && cs.DayOfWeek == nextDow && cs.CourseOffering.IsActive)
            .OrderBy(cs => cs.TimeSlot.SlotNumber)
            .ToListAsync(ct);

        var nextDayItems = nextDaySchedules.Select(cs =>
        {
            var conf = cs.Confirmations.FirstOrDefault(c => c.ClassDate == nextTeachingDate);
            return new DashboardScheduleItemDto
            {
                ScheduleId = cs.ScheduleId,
                SlotNumber = cs.SlotNumber,
                StartTime = cs.TimeSlot.StartTime,
                EndTime = cs.TimeSlot.EndTime,
                CourseCode = cs.CourseOffering.Course.CourseCode,
                CourseTitle = cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                RoomNumber = cs.Room.RoomNumber,
                Building = cs.Room.Building,
                TeacherName = teacher.User.FullName ?? "Instructor",
                Status = "Scheduled",
                ConfirmationStatus = conf?.ConfirmationStatus ?? "Pending"
            };
        }).ToList();

        // Operational Counts
        var pendingConfirmationsCount = nextDayItems.Count(i => i.ConfirmationStatus == "Pending");
        var confirmedClassesCount = nextDayItems.Count(i => i.ConfirmationStatus == "Confirmed");

        var availableReleasedSlotsCount = await _dbContext.ClassConfirmations
            .AsNoTracking()
            .Where(cc => cc.ClassDate == nextTeachingDate && (cc.ConfirmationStatus == "Declined" || cc.ConfirmationStatus == "AutoReleased"))
            .Where(cc => !_dbContext.SlotReservations.Any(sr => sr.OriginalScheduleId == cc.ScheduleId && sr.ClassDate == cc.ClassDate && (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved")))
            .CountAsync(ct);

        var teacherReservationsCount = await _dbContext.SlotReservations.AsNoTracking()
            .CountAsync(sr => sr.ReservingTeacherId == teacher.TeacherId && sr.ReservationStatus == "Reserved", ct);

        var upcomingAssignmentsCount = await _dbContext.Assignments.AsNoTracking()
            .CountAsync(a => a.TeacherId == teacher.TeacherId && a.Deadline > DateTime.UtcNow, ct);

        var unreadNotificationsCount = await _notificationService.GetUnreadCountAsync(userId, ct);

        return new TeacherDashboardViewModel
        {
            UserId = userId,
            TeacherId = teacher.TeacherId,
            FullName = teacher.User.FullName ?? "Teacher",
            Email = teacher.User.Email ?? string.Empty,
            Designation = teacher.Designation,
            DepartmentName = teacher.Department.Name,
            RoomNumber = teacher.OfficeRoom,
            ActiveOfferingsCount = teacher.PrimaryOfferings.Count(po => po.IsActive),
            PendingConfirmationsCount = pendingConfirmationsCount,
            ConfirmedClassesCount = confirmedClassesCount,
            AvailableReleasedSlotsCount = availableReleasedSlotsCount,
            TeacherReservationsCount = teacherReservationsCount,
            UpcomingAssignmentsCount = upcomingAssignmentsCount,
            UnreadNotificationsCount = unreadNotificationsCount,
            NextTeachingDayDate = nextTeachingDate.ToString("yyyy-MM-dd"),
            NextTeachingDayName = _calendarService.GetDayName(nextTeachingDate),
            IsPastDeadline = deadlineStatus.IsPassed,
            TodayClasses = todaySchedules,
            NextTeachingDayClasses = nextDayItems
        };
    }

    public async Task<StudentDashboardViewModel> GetStudentDashboardAsync(int userId, CancellationToken ct = default)
    {
        var student = await _dbContext.Students
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .Include(s => s.Section)
            .Include(s => s.Enrollments).ThenInclude(e => e.CourseOffering)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, ct);

        if (student == null)
        {
            throw new KeyNotFoundException($"Student profile not found for user ID {userId}.");
        }

        var today = _calendarService.GetCampusToday();
        var todayDow = _calendarService.GetSqlDayOfWeek(today);

        var nextTeachingDate = _calendarService.GetNextTeachingDate();
        var nextDow = _calendarService.GetSqlDayOfWeek(nextTeachingDate);

        var enrolledOfferingIds = student.Enrollments
            .Where(e => e.Status == "Enrolled" && e.CourseOffering.IsActive)
            .Select(e => e.OfferingId)
            .ToList();

        // Today's schedule
        var todaySchedule = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.Teacher).ThenInclude(t => t.User)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Where(cs => enrolledOfferingIds.Contains(cs.OfferingId) && cs.DayOfWeek == todayDow)
            .OrderBy(cs => cs.TimeSlot.SlotNumber)
            .Select(cs => new DashboardScheduleItemDto
            {
                ScheduleId = cs.ScheduleId,
                SlotNumber = cs.SlotNumber,
                StartTime = cs.TimeSlot.StartTime,
                EndTime = cs.TimeSlot.EndTime,
                CourseCode = cs.CourseOffering.Course.CourseCode,
                CourseTitle = cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                RoomNumber = cs.Room.RoomNumber,
                Building = cs.Room.Building,
                TeacherName = cs.Teacher.User.FullName ?? "Instructor",
                Status = "Scheduled",
                ConfirmationStatus = "Scheduled"
            })
            .ToListAsync(ct);

        // Upcoming classes for next teaching day
        var upcomingClasses = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.Teacher).ThenInclude(t => t.User)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Confirmations)
            .Where(cs => enrolledOfferingIds.Contains(cs.OfferingId) && cs.DayOfWeek == nextDow)
            .OrderBy(cs => cs.TimeSlot.SlotNumber)
            .ToListAsync(ct);

        var upcomingItems = upcomingClasses.Select(cs =>
        {
            var conf = cs.Confirmations.FirstOrDefault(c => c.ClassDate == nextTeachingDate);
            return new DashboardScheduleItemDto
            {
                ScheduleId = cs.ScheduleId,
                SlotNumber = cs.SlotNumber,
                StartTime = cs.TimeSlot.StartTime,
                EndTime = cs.TimeSlot.EndTime,
                CourseCode = cs.CourseOffering.Course.CourseCode,
                CourseTitle = cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                RoomNumber = cs.Room.RoomNumber,
                Building = cs.Room.Building,
                TeacherName = cs.Teacher.User.FullName ?? "Instructor",
                Status = "Scheduled",
                ConfirmationStatus = conf?.ConfirmationStatus ?? "Pending"
            };
        }).ToList();

        // Upcoming assignments
        var assignments = await _dbContext.Assignments
            .AsNoTracking()
            .Include(a => a.CourseOffering).ThenInclude(co => co.Course)
            .Include(a => a.Teacher).ThenInclude(t => t.User)
            .Include(a => a.Extensions)
            .Include(a => a.Submissions)
            .Where(a => enrolledOfferingIds.Contains(a.OfferingId) && a.Deadline > DateTime.UtcNow)
            .OrderBy(a => a.Deadline)
            .Take(5)
            .ToListAsync(ct);

        var assignmentDtos = assignments.Select(a =>
        {
            var ext = a.Extensions.FirstOrDefault(e => e.StudentId == student.StudentId);
            var sub = a.Submissions.FirstOrDefault(s => s.StudentId == student.StudentId);
            var effDeadline = ext?.ExtendedDeadline ?? a.Deadline;

            return new AssignmentDto
            {
                AssignmentId = a.AssignmentId,
                OfferingId = a.OfferingId,
                CourseCode = a.CourseOffering.Course.CourseCode,
                CourseTitle = a.CourseOffering.Course.CourseTitle,
                TeacherId = a.TeacherId,
                TeacherName = a.Teacher.User.FullName ?? "Instructor",
                Title = a.Title,
                Description = a.Description,
                Deadline = a.Deadline,
                EffectiveDeadline = effDeadline,
                MaxMarks = a.MaxMarks,
                HasApprovedExtension = ext != null,
                HasSubmitted = sub != null,
                SubmissionStatus = sub?.Status
            };
        }).ToList();

        // Recent Notices for student
        var notices = await _noticeService.GetVisibleNoticesAsync(userId, null, ct);
        var recentNotices = notices.Take(5).ToList();

        var unreadNotificationsCount = await _notificationService.GetUnreadCountAsync(userId, ct);

        return new StudentDashboardViewModel
        {
            UserId = userId,
            StudentId = student.StudentId,
            StudentIdNumber = student.StudentIdNumber,
            FullName = student.User.FullName ?? "Student",
            Email = student.User.Email ?? string.Empty,
            DepartmentName = student.Department.Name,
            SectionName = student.Section.SectionName,
            Batch = student.Semester.Batch,
            EnrolledCoursesCount = enrolledOfferingIds.Count,
            UnreadNotificationsCount = unreadNotificationsCount,
            TodaySchedule = todaySchedule,
            UpcomingClasses = upcomingItems,
            UpcomingAssignments = assignmentDtos,
            RecentNotices = recentNotices
        };
    }

    public async Task<CRDashboardViewModel> GetCRDashboardAsync(int userId, CancellationToken ct = default)
    {
        var section = await _dbContext.Sections
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ClassRepresentativeUserId == userId, ct);

        var crUser = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);

        var studentProfile = await _dbContext.Students
            .Include(s => s.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, ct);

        var today = _calendarService.GetCampusToday();
        var todayDow = _calendarService.GetSqlDayOfWeek(today);

        var nextTeachingDate = _calendarService.GetNextTeachingDate();
        var nextDow = _calendarService.GetSqlDayOfWeek(nextTeachingDate);

        var sectionId = section?.SectionId ?? studentProfile?.SectionId ?? 0;

        // Section's today schedule
        var todaySchedule = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.Teacher).ThenInclude(t => t.User)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Where(cs => cs.CourseOffering.SectionId == sectionId && cs.DayOfWeek == todayDow && cs.CourseOffering.IsActive)
            .OrderBy(cs => cs.TimeSlot.SlotNumber)
            .Select(cs => new DashboardScheduleItemDto
            {
                ScheduleId = cs.ScheduleId,
                SlotNumber = cs.SlotNumber,
                StartTime = cs.TimeSlot.StartTime,
                EndTime = cs.TimeSlot.EndTime,
                CourseCode = cs.CourseOffering.Course.CourseCode,
                CourseTitle = cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                RoomNumber = cs.Room.RoomNumber,
                Building = cs.Room.Building,
                TeacherName = cs.Teacher.User.FullName ?? "Instructor",
                Status = "Scheduled",
                ConfirmationStatus = "Scheduled"
            })
            .ToListAsync(ct);

        // Section's next teaching day schedule
        var nextTeachingSchedule = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.Teacher).ThenInclude(t => t.User)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Course)
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Section)
            .Include(cs => cs.Confirmations)
            .Where(cs => cs.CourseOffering.SectionId == sectionId && cs.DayOfWeek == nextDow && cs.CourseOffering.IsActive)
            .OrderBy(cs => cs.TimeSlot.SlotNumber)
            .ToListAsync(ct);

        var nextTeachingItems = nextTeachingSchedule.Select(cs =>
        {
            var conf = cs.Confirmations.FirstOrDefault(c => c.ClassDate == nextTeachingDate);
            return new DashboardScheduleItemDto
            {
                ScheduleId = cs.ScheduleId,
                SlotNumber = cs.SlotNumber,
                StartTime = cs.TimeSlot.StartTime,
                EndTime = cs.TimeSlot.EndTime,
                CourseCode = cs.CourseOffering.Course.CourseCode,
                CourseTitle = cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                RoomNumber = cs.Room.RoomNumber,
                Building = cs.Room.Building,
                TeacherName = cs.Teacher.User.FullName ?? "Instructor",
                Status = "Scheduled",
                ConfirmationStatus = conf?.ConfirmationStatus ?? "Pending"
            };
        }).ToList();

        // Notices for CR
        var notices = await _noticeService.GetVisibleNoticesAsync(userId, null, ct);
        var recentNotices = notices.Take(5).ToList();

        var unreadNotificationsCount = await _notificationService.GetUnreadCountAsync(userId, ct);

        return new CRDashboardViewModel
        {
            UserId = userId,
            StudentId = studentProfile?.StudentId,
            FullName = crUser?.FullName ?? studentProfile?.User?.FullName ?? "Class Representative",
            Email = crUser?.Email ?? studentProfile?.User?.Email ?? string.Empty,
            SectionId = sectionId,
            SectionName = section?.SectionName ?? "Section A",
            DepartmentName = section?.Department?.Name ?? "Academic Department",
            Batch = section?.Semester?.Batch ?? "Current Batch",
            CanPublishNotice = true,
            UnreadNotificationsCount = unreadNotificationsCount,
            TodaySchedule = todaySchedule,
            NextTeachingDaySchedule = nextTeachingItems,
            RecentNotices = recentNotices
        };
    }
}
