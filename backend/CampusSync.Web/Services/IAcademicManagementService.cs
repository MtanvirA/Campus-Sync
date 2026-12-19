using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IAcademicManagementService
{
    // Departments
    Task<IEnumerable<DepartmentItemViewModel>> GetDepartmentsAsync(CancellationToken ct = default);
    Task<Department?> GetDepartmentByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateDepartmentAsync(DepartmentCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateDepartmentAsync(DepartmentCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleDepartmentStatusAsync(int id, CancellationToken ct = default);

    // Semesters
    Task<IEnumerable<SemesterItemViewModel>> GetSemestersAsync(CancellationToken ct = default);
    Task<Semester?> GetSemesterByIdAsync(int id, CancellationToken ct = default);
    Task<Semester?> GetActiveSemesterAsync(CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateSemesterAsync(SemesterCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateSemesterAsync(SemesterCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ActivateSemesterAsync(int id, CancellationToken ct = default);

    // Courses
    Task<IEnumerable<CourseItemViewModel>> GetCoursesAsync(int? departmentId = null, CancellationToken ct = default);
    Task<Course?> GetCourseByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateCourseAsync(CourseCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateCourseAsync(CourseCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleCourseStatusAsync(int id, CancellationToken ct = default);

    // Sections
    Task<IEnumerable<SectionItemViewModel>> GetSectionsAsync(int? departmentId = null, int? semesterId = null, CancellationToken ct = default);
    Task<Section?> GetSectionByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateSectionAsync(SectionCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateSectionAsync(SectionCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> AssignClassRepresentativeAsync(int sectionId, int? studentUserId, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleSectionStatusAsync(int id, CancellationToken ct = default);

    // Teachers
    Task<IEnumerable<TeacherItemViewModel>> GetTeachersAsync(int? departmentId = null, CancellationToken ct = default);
    Task<Teacher?> GetTeacherByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateTeacherAsync(TeacherCreateViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateTeacherAsync(TeacherEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleTeacherStatusAsync(int id, CancellationToken ct = default);

    // Students
    Task<IEnumerable<StudentItemViewModel>> GetStudentsAsync(int? sectionId = null, int? departmentId = null, CancellationToken ct = default);
    Task<Student?> GetStudentByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateStudentAsync(StudentCreateViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateStudentAsync(StudentEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleStudentStatusAsync(int id, CancellationToken ct = default);

    // Rooms & Laboratories
    Task<IEnumerable<RoomItemViewModel>> GetRoomsAsync(string? type = null, CancellationToken ct = default);
    Task<Room?> GetRoomByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateRoomAsync(RoomCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateRoomAsync(RoomCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleRoomStatusAsync(int id, CancellationToken ct = default);

    // Teacher Assignments (CourseOfferings)
    Task<IEnumerable<CourseOfferingItemViewModel>> GetCourseOfferingsAsync(int? semesterId = null, int? departmentId = null, int? sectionId = null, CancellationToken ct = default);
    Task<CourseOffering?> GetCourseOfferingByIdAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CreateCourseOfferingAsync(CourseOfferingCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateCourseOfferingAsync(CourseOfferingCreateEditViewModel model, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ToggleCourseOfferingStatusAsync(int id, CancellationToken ct = default);

    // Course Enrollments
    Task<IEnumerable<CourseEnrollmentItemViewModel>> GetEnrollmentsByOfferingAsync(int offeringId, CancellationToken ct = default);
    Task<IEnumerable<CourseEnrollmentItemViewModel>> GetEnrollmentsByStudentAsync(int studentId, CancellationToken ct = default);
    Task<(bool Success, string? Error)> EnrollStudentAsync(int offeringId, int studentId, CancellationToken ct = default);
    Task<(bool Success, string? Error)> DropEnrollmentAsync(int enrollmentId, CancellationToken ct = default);
}
