using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusSync.Web.ViewModels;

#region Departments
public class DepartmentItemViewModel
{
    public int DepartmentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Faculty { get; set; } = string.Empty;
    public string? HeadOfDepartmentName { get; set; }
    public int TeachersCount { get; set; }
    public int StudentsCount { get; set; }
    public int CoursesCount { get; set; }
    public bool IsActive { get; set; }
}

public class DepartmentCreateEditViewModel
{
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Department code is required (e.g. CSE).")]
    [StringLength(20, ErrorMessage = "Code cannot exceed 20 characters.")]
    [Display(Name = "Department Code")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department name is required.")]
    [StringLength(150, ErrorMessage = "Name cannot exceed 150 characters.")]
    [Display(Name = "Department Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Faculty name is required.")]
    [StringLength(150, ErrorMessage = "Faculty cannot exceed 150 characters.")]
    [Display(Name = "Faculty")]
    public string Faculty { get; set; } = string.Empty;

    [Display(Name = "Active Status")]
    public bool IsActive { get; set; } = true;
}
#endregion

#region Semesters
public class SemesterItemViewModel
{
    public int SemesterId { get; set; }
    public byte SemesterNumber { get; set; }
    public string Batch { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }
    public int SectionsCount { get; set; }
    public int OfferingsCount { get; set; }
}

public class SemesterCreateEditViewModel
{
    public int SemesterId { get; set; }

    [Required(ErrorMessage = "Semester number is required (1 to 8).")]
    [Range(1, 8, ErrorMessage = "Semester number must be between 1 and 8.")]
    [Display(Name = "Semester Number")]
    public byte SemesterNumber { get; set; } = 1;

    [Required(ErrorMessage = "Batch is required (e.g. 2021-22).")]
    [StringLength(30, ErrorMessage = "Batch cannot exceed 30 characters.")]
    [Display(Name = "Batch")]
    public string Batch { get; set; } = string.Empty;

    [Required(ErrorMessage = "Academic Year is required (e.g. 2025-2026).")]
    [StringLength(20, ErrorMessage = "Academic year cannot exceed 20 characters.")]
    [Display(Name = "Academic Year")]
    public string AcademicYear { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required (e.g. 5th Semester).")]
    [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
    [Display(Name = "Semester Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Required(ErrorMessage = "End date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(6));

    [Display(Name = "Active for Scheduling")]
    public bool IsActive { get; set; }
}
#endregion

#region Courses
public class CourseItemViewModel
{
    public int CourseId { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public byte SemesterNumber { get; set; }
    public string CourseType { get; set; } = "Theory";
    public bool IsActive { get; set; }
    public int ActiveOfferingsCount { get; set; }
}

public class CourseCreateEditViewModel
{
    public int CourseId { get; set; }

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Course code is required (e.g. CSE-311).")]
    [StringLength(20, ErrorMessage = "Course code cannot exceed 20 characters.")]
    [Display(Name = "Course Code")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course title is required.")]
    [StringLength(150, ErrorMessage = "Course title cannot exceed 150 characters.")]
    [Display(Name = "Course Title")]
    public string CourseTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Credits are required.")]
    [Range(0.0, 6.0, ErrorMessage = "Credits must be between 0.0 and 6.0.")]
    [Display(Name = "Credits")]
    public decimal Credits { get; set; } = 3.0m;

    [Required(ErrorMessage = "Semester number is required.")]
    [Range(1, 8, ErrorMessage = "Semester must be between 1 and 8.")]
    [Display(Name = "Semester Number")]
    public byte SemesterNumber { get; set; } = 1;

    [Required(ErrorMessage = "Course type is required.")]
    [Display(Name = "Course Type")]
    public string CourseType { get; set; } = "Theory";

    [Display(Name = "Active Status")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<SelectListItem>? Departments { get; set; }
}
#endregion

#region Sections
public class SectionItemViewModel
{
    public int SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public int SemesterId { get; set; }
    public string SemesterTitle { get; set; } = string.Empty;
    public string Batch { get; set; } = string.Empty;
    public int? ClassRepresentativeUserId { get; set; }
    public string? ClassRepresentativeName { get; set; }
    public int StudentsCount { get; set; }
    public int OfferingsCount { get; set; }
    public bool IsActive { get; set; }
}

public class SectionCreateEditViewModel
{
    public int SectionId { get; set; }

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Semester is required.")]
    [Display(Name = "Semester")]
    public int SemesterId { get; set; }

    [Required(ErrorMessage = "Section name is required (e.g. A, B).")]
    [StringLength(10, ErrorMessage = "Section name cannot exceed 10 characters.")]
    [Display(Name = "Section Name")]
    public string SectionName { get; set; } = string.Empty;

    [Display(Name = "Class Representative")]
    public int? ClassRepresentativeUserId { get; set; }

    [Display(Name = "Active Status")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<SelectListItem>? Departments { get; set; }
    public IEnumerable<SelectListItem>? Semesters { get; set; }
    public IEnumerable<SelectListItem>? AvailableStudents { get; set; }
}
#endregion

#region Teachers
public class TeacherItemViewModel
{
    public int TeacherId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? LecturerInitials { get; set; }
    public string Designation { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string? OfficeRoom { get; set; }
    public string Status { get; set; } = "Active";
    public bool IsUserActive { get; set; }
    public int PrimaryOfferingsCount { get; set; }
}

public class TeacherCreateViewModel
{
    [Required(ErrorMessage = "Full Name is required.")]
    [StringLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Official Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(160, ErrorMessage = "Email cannot exceed 160 characters.")]
    [Display(Name = "Official Email")]
    public string Email { get; set; } = string.Empty;

    [StringLength(10, ErrorMessage = "Initials cannot exceed 10 characters.")]
    [Display(Name = "Lecturer Initials (e.g. AS)")]
    public string? Initials { get; set; }

    [Required(ErrorMessage = "Initial Password is required.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "Initial Password")]
    public string Password { get; set; } = "CampusSync2026!#";

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Designation is required.")]
    [StringLength(100, ErrorMessage = "Designation cannot exceed 100 characters.")]
    [Display(Name = "Designation (e.g. Assistant Professor)")]
    public string Designation { get; set; } = "Assistant Professor";

    [StringLength(50, ErrorMessage = "Office room cannot exceed 50 characters.")]
    [Display(Name = "Office Room")]
    public string? OfficeRoom { get; set; }

    public IEnumerable<SelectListItem>? Departments { get; set; }
}

public class TeacherEditViewModel
{
    public int TeacherId { get; set; }
    public int UserId { get; set; }

    [Required(ErrorMessage = "Full Name is required.")]
    [StringLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(10, ErrorMessage = "Initials cannot exceed 10 characters.")]
    [Display(Name = "Lecturer Initials")]
    public string? Initials { get; set; }

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Designation is required.")]
    [StringLength(100, ErrorMessage = "Designation cannot exceed 100 characters.")]
    [Display(Name = "Designation")]
    public string Designation { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Office room cannot exceed 50 characters.")]
    [Display(Name = "Office Room")]
    public string? OfficeRoom { get; set; }

    [Required(ErrorMessage = "Status is required.")]
    [Display(Name = "Academic Status")]
    public string Status { get; set; } = "Active";

    [Display(Name = "Account Active")]
    public bool IsUserActive { get; set; } = true;

    public IEnumerable<SelectListItem>? Departments { get; set; }
}
#endregion

#region Students
public class StudentItemViewModel
{
    public int StudentId { get; set; }
    public int UserId { get; set; }
    public string StudentIdNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string Batch { get; set; } = string.Empty;
    public string EnrollmentSession { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public bool IsUserActive { get; set; }
    public int EnrolledCoursesCount { get; set; }
}

public class StudentCreateViewModel
{
    [Required(ErrorMessage = "Full Name is required.")]
    [StringLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Institutional Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(160, ErrorMessage = "Email cannot exceed 160 characters.")]
    [Display(Name = "Institutional Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Student ID/Roll is required.")]
    [StringLength(30, ErrorMessage = "Student ID cannot exceed 30 characters.")]
    [Display(Name = "Student ID / Roll (e.g. 2102001)")]
    public string StudentIdNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Initial Password is required.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "Initial Password")]
    public string Password { get; set; } = "CampusSync2026!#";

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Semester is required.")]
    [Display(Name = "Semester")]
    public int SemesterId { get; set; }

    [Required(ErrorMessage = "Section is required.")]
    [Display(Name = "Section")]
    public int SectionId { get; set; }

    [Required(ErrorMessage = "Enrollment Session is required (e.g. 2021-2022).")]
    [StringLength(30, ErrorMessage = "Enrollment session cannot exceed 30 characters.")]
    [Display(Name = "Enrollment Session")]
    public string EnrollmentSession { get; set; } = "2021-2022";

    public IEnumerable<SelectListItem>? Departments { get; set; }
    public IEnumerable<SelectListItem>? Semesters { get; set; }
    public IEnumerable<SelectListItem>? Sections { get; set; }
}

public class StudentEditViewModel
{
    public int StudentId { get; set; }
    public int UserId { get; set; }

    [Required(ErrorMessage = "Full Name is required.")]
    [StringLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Student ID/Roll is required.")]
    [StringLength(30, ErrorMessage = "Student ID cannot exceed 30 characters.")]
    [Display(Name = "Student ID / Roll")]
    public string StudentIdNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Semester is required.")]
    [Display(Name = "Semester")]
    public int SemesterId { get; set; }

    [Required(ErrorMessage = "Section is required.")]
    [Display(Name = "Section")]
    public int SectionId { get; set; }

    [Required(ErrorMessage = "Enrollment Session is required.")]
    [StringLength(30, ErrorMessage = "Enrollment session cannot exceed 30 characters.")]
    [Display(Name = "Enrollment Session")]
    public string EnrollmentSession { get; set; } = string.Empty;

    [Required(ErrorMessage = "Status is required.")]
    [Display(Name = "Academic Status")]
    public string Status { get; set; } = "Active";

    [Display(Name = "Account Active")]
    public bool IsUserActive { get; set; } = true;

    public IEnumerable<SelectListItem>? Departments { get; set; }
    public IEnumerable<SelectListItem>? Semesters { get; set; }
    public IEnumerable<SelectListItem>? Sections { get; set; }
}
#endregion

#region Rooms & Laboratories
public class RoomItemViewModel
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string Type { get; set; } = "Classroom";
    public int Capacity { get; set; }
    public bool IsAvailable { get; set; }
    public int SchedulesCount { get; set; }
}

public class RoomCreateEditViewModel
{
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Room number/name is required (e.g. CR-301).")]
    [StringLength(30, ErrorMessage = "Room number cannot exceed 30 characters.")]
    [Display(Name = "Room Number / Code")]
    public string RoomNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Building name is required (e.g. Academic Building 1).")]
    [StringLength(100, ErrorMessage = "Building cannot exceed 100 characters.")]
    [Display(Name = "Building / Location")]
    public string Building { get; set; } = string.Empty;

    [Required(ErrorMessage = "Room type is required.")]
    [Display(Name = "Room Classification")]
    public string Type { get; set; } = "Classroom";

    [Required(ErrorMessage = "Capacity is required.")]
    [Range(1, 500, ErrorMessage = "Capacity must be greater than zero.")]
    [Display(Name = "Capacity (Seats)")]
    public int Capacity { get; set; } = 60;

    [Display(Name = "Available for Scheduling")]
    public bool IsAvailable { get; set; } = true;
}
#endregion

#region Teacher Assignments (CourseOfferings)
public class CourseOfferingItemViewModel
{
    public int OfferingId { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public int SemesterId { get; set; }
    public string SemesterTitle { get; set; } = string.Empty;
    public string Batch { get; set; } = string.Empty;
    public int SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public int PrimaryTeacherId { get; set; }
    public string PrimaryTeacherName { get; set; } = string.Empty;
    public int MaxStudents { get; set; }
    public int EnrolledStudentsCount { get; set; }
    public bool IsActive { get; set; }
}

public class CourseOfferingCreateEditViewModel
{
    public int OfferingId { get; set; }

    [Required(ErrorMessage = "Course is required.")]
    [Display(Name = "Course")]
    public int CourseId { get; set; }

    [Required(ErrorMessage = "Semester is required.")]
    [Display(Name = "Semester")]
    public int SemesterId { get; set; }

    [Required(ErrorMessage = "Section is required.")]
    [Display(Name = "Section")]
    public int SectionId { get; set; }

    [Required(ErrorMessage = "Primary Assigned Teacher is required.")]
    [Display(Name = "Primary Teacher")]
    public int PrimaryTeacherId { get; set; }

    [Required(ErrorMessage = "Max capacity is required.")]
    [Range(1, 200, ErrorMessage = "Max students must be between 1 and 200.")]
    [Display(Name = "Max Enrollment Capacity")]
    public int MaxStudents { get; set; } = 60;

    [Display(Name = "Active Offering")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<SelectListItem>? Courses { get; set; }
    public IEnumerable<SelectListItem>? Semesters { get; set; }
    public IEnumerable<SelectListItem>? Sections { get; set; }
    public IEnumerable<SelectListItem>? Teachers { get; set; }
}
#endregion

#region Enrollments
public class CourseEnrollmentItemViewModel
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public string StudentIdNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public int OfferingId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
    public string Status { get; set; } = "Enrolled";
}

public class CourseEnrollmentCreateViewModel
{
    [Required(ErrorMessage = "Course offering is required.")]
    [Display(Name = "Course Offering")]
    public int OfferingId { get; set; }

    [Required(ErrorMessage = "Student is required.")]
    [Display(Name = "Student to Enroll")]
    public int StudentId { get; set; }

    public IEnumerable<SelectListItem>? CourseOfferings { get; set; }
    public IEnumerable<SelectListItem>? Students { get; set; }
}
#endregion
