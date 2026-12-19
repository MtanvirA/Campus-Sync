using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class AcademicManagementService : IAcademicManagementService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<AcademicManagementService> _logger;

    public AcademicManagementService(
        CampusSyncDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IAuditService auditService,
        ICurrentUserService currentUserService,
        ILogger<AcademicManagementService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _auditService = auditService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    #region Departments
    public async Task<IEnumerable<DepartmentItemViewModel>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        return await _dbContext.Departments
            .AsNoTracking()
            .Select(d => new DepartmentItemViewModel
            {
                DepartmentId = d.DepartmentId,
                Code = d.Code,
                Name = d.Name,
                Faculty = d.Faculty,
                HeadOfDepartmentName = d.HeadOfDepartment != null ? d.HeadOfDepartment.FullName : null,
                TeachersCount = d.Teachers.Count,
                StudentsCount = d.Students.Count,
                CoursesCount = d.Courses.Count,
                IsActive = d.IsActive
            })
            .OrderBy(d => d.Code)
            .ToListAsync(ct);
    }

    public async Task<Department?> GetDepartmentByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Departments.FirstOrDefaultAsync(d => d.DepartmentId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateDepartmentAsync(DepartmentCreateEditViewModel model, CancellationToken ct = default)
    {
        var codeUpper = model.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Departments.AnyAsync(d => d.Code == codeUpper, ct))
        {
            return (false, $"Department code '{codeUpper}' is already registered.");
        }

        var department = new Department
        {
            Code = codeUpper,
            Name = model.Name.Trim(),
            Faculty = model.Faculty.Trim(),
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Departments.Add(department);
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "Department",
            "Department",
            department.DepartmentId.ToString(),
            department.Code,
            $"Created department {department.Name} ({department.Code})",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateDepartmentAsync(DepartmentCreateEditViewModel model, CancellationToken ct = default)
    {
        var department = await _dbContext.Departments.FirstOrDefaultAsync(d => d.DepartmentId == model.DepartmentId, ct);
        if (department == null)
        {
            return (false, "Department not found.");
        }

        var codeUpper = model.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Departments.AnyAsync(d => d.Code == codeUpper && d.DepartmentId != model.DepartmentId, ct))
        {
            return (false, $"Department code '{codeUpper}' is already in use by another department.");
        }

        department.Code = codeUpper;
        department.Name = model.Name.Trim();
        department.Faculty = model.Faculty.Trim();
        department.IsActive = model.IsActive;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Department",
            "Department",
            department.DepartmentId.ToString(),
            department.Code,
            $"Updated department {department.Name} ({department.Code})",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleDepartmentStatusAsync(int id, CancellationToken ct = default)
    {
        var department = await _dbContext.Departments.FirstOrDefaultAsync(d => d.DepartmentId == id, ct);
        if (department == null) return (false, "Department not found.");

        department.IsActive = !department.IsActive;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            department.IsActive ? "Activate" : "Deactivate",
            "Department",
            "Department",
            department.DepartmentId.ToString(),
            department.Code,
            $"Department {department.Code} set to {(department.IsActive ? "Active" : "Inactive")}",
            ct);

        return (true, null);
    }
    #endregion

    #region Semesters
    public async Task<IEnumerable<SemesterItemViewModel>> GetSemestersAsync(CancellationToken ct = default)
    {
        return await _dbContext.Semesters
            .AsNoTracking()
            .Select(s => new SemesterItemViewModel
            {
                SemesterId = s.SemesterId,
                SemesterNumber = s.SemesterNumber,
                Batch = s.Batch,
                AcademicYear = s.AcademicYear,
                Title = s.Title,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = s.IsActive,
                SectionsCount = s.Sections.Count,
                OfferingsCount = s.CourseOfferings.Count
            })
            .OrderByDescending(s => s.IsActive)
            .ThenByDescending(s => s.AcademicYear)
            .ThenBy(s => s.SemesterNumber)
            .ToListAsync(ct);
    }

    public async Task<Semester?> GetSemesterByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Semesters.FirstOrDefaultAsync(s => s.SemesterId == id, ct);
    }

    public async Task<Semester?> GetActiveSemesterAsync(CancellationToken ct = default)
    {
        return await _dbContext.Semesters.FirstOrDefaultAsync(s => s.IsActive, ct);
    }

    public async Task<(bool Success, string? Error)> CreateSemesterAsync(SemesterCreateEditViewModel model, CancellationToken ct = default)
    {
        if (model.EndDate < model.StartDate)
        {
            return (false, "End date must be greater than or equal to start date.");
        }

        var batchClean = model.Batch.Trim();
        var yearClean = model.AcademicYear.Trim();

        if (await _dbContext.Semesters.AnyAsync(s => s.Batch == batchClean && s.SemesterNumber == model.SemesterNumber && s.AcademicYear == yearClean, ct))
        {
            return (false, $"A semester for Batch '{batchClean}', Semester {model.SemesterNumber}, and Year '{yearClean}' already exists.");
        }

        var semester = new Semester
        {
            SemesterNumber = model.SemesterNumber,
            Batch = batchClean,
            AcademicYear = yearClean,
            Title = model.Title.Trim(),
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        if (semester.IsActive)
        {
            // Set all other semesters inactive to ensure single active semester context for scheduling
            var activeSemesters = await _dbContext.Semesters.Where(s => s.IsActive).ToListAsync(ct);
            foreach (var active in activeSemesters)
            {
                active.IsActive = false;
            }
        }

        _dbContext.Semesters.Add(semester);
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "Semester",
            "Semester",
            semester.SemesterId.ToString(),
            semester.Title,
            $"Created semester {semester.Title} ({semester.Batch})",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateSemesterAsync(SemesterCreateEditViewModel model, CancellationToken ct = default)
    {
        if (model.EndDate < model.StartDate)
        {
            return (false, "End date must be greater than or equal to start date.");
        }

        var semester = await _dbContext.Semesters.FirstOrDefaultAsync(s => s.SemesterId == model.SemesterId, ct);
        if (semester == null) return (false, "Semester not found.");

        var batchClean = model.Batch.Trim();
        var yearClean = model.AcademicYear.Trim();

        if (await _dbContext.Semesters.AnyAsync(s => s.Batch == batchClean && s.SemesterNumber == model.SemesterNumber && s.AcademicYear == yearClean && s.SemesterId != model.SemesterId, ct))
        {
            return (false, $"A semester for Batch '{batchClean}', Semester {model.SemesterNumber}, and Year '{yearClean}' already exists.");
        }

        semester.SemesterNumber = model.SemesterNumber;
        semester.Batch = batchClean;
        semester.AcademicYear = yearClean;
        semester.Title = model.Title.Trim();
        semester.StartDate = model.StartDate;
        semester.EndDate = model.EndDate;

        if (model.IsActive && !semester.IsActive)
        {
            var otherActives = await _dbContext.Semesters.Where(s => s.IsActive && s.SemesterId != semester.SemesterId).ToListAsync(ct);
            foreach (var s in otherActives) s.IsActive = false;
            semester.IsActive = true;
        }
        else if (!model.IsActive)
        {
            semester.IsActive = false;
        }

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Semester",
            "Semester",
            semester.SemesterId.ToString(),
            semester.Title,
            $"Updated semester {semester.Title}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ActivateSemesterAsync(int id, CancellationToken ct = default)
    {
        var targetSemester = await _dbContext.Semesters.FirstOrDefaultAsync(s => s.SemesterId == id, ct);
        if (targetSemester == null) return (false, "Semester not found.");

        var allSemesters = await _dbContext.Semesters.ToListAsync(ct);
        foreach (var s in allSemesters)
        {
            s.IsActive = (s.SemesterId == id);
        }

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Activate",
            "Semester",
            "Semester",
            targetSemester.SemesterId.ToString(),
            targetSemester.Title,
            $"Activated semester {targetSemester.Title} for active academic scheduling (BR-14)",
            ct);

        return (true, null);
    }
    #endregion

    #region Courses
    public async Task<IEnumerable<CourseItemViewModel>> GetCoursesAsync(int? departmentId = null, CancellationToken ct = default)
    {
        var query = _dbContext.Courses.AsNoTracking();
        if (departmentId.HasValue)
        {
            query = query.Where(c => c.DepartmentId == departmentId.Value);
        }

        return await query
            .Select(c => new CourseItemViewModel
            {
                CourseId = c.CourseId,
                DepartmentId = c.DepartmentId,
                DepartmentCode = c.Department.Code,
                CourseCode = c.CourseCode,
                CourseTitle = c.CourseTitle,
                Credits = c.Credits,
                SemesterNumber = c.SemesterNumber,
                CourseType = c.CourseType,
                IsActive = c.IsActive,
                ActiveOfferingsCount = c.CourseOfferings.Count(co => co.IsActive)
            })
            .OrderBy(c => c.CourseCode)
            .ToListAsync(ct);
    }

    public async Task<Course?> GetCourseByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Courses
            .Include(c => c.Department)
            .FirstOrDefaultAsync(c => c.CourseId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateCourseAsync(CourseCreateEditViewModel model, CancellationToken ct = default)
    {
        var codeUpper = model.CourseCode.Trim().ToUpperInvariant();
        if (await _dbContext.Courses.AnyAsync(c => c.CourseCode == codeUpper, ct))
        {
            return (false, $"Course with code '{codeUpper}' already exists.");
        }

        if (!await _dbContext.Departments.AnyAsync(d => d.DepartmentId == model.DepartmentId, ct))
        {
            return (false, "Specified department does not exist.");
        }

        var course = new Course
        {
            DepartmentId = model.DepartmentId,
            CourseCode = codeUpper,
            CourseTitle = model.CourseTitle.Trim(),
            Credits = model.Credits,
            SemesterNumber = model.SemesterNumber,
            CourseType = model.CourseType,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Courses.Add(course);
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "Course",
            "Course",
            course.CourseId.ToString(),
            course.CourseCode,
            $"Created course {course.CourseCode} - {course.CourseTitle} ({course.Credits} credits)",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateCourseAsync(CourseCreateEditViewModel model, CancellationToken ct = default)
    {
        var course = await _dbContext.Courses.FirstOrDefaultAsync(c => c.CourseId == model.CourseId, ct);
        if (course == null) return (false, "Course not found.");

        var codeUpper = model.CourseCode.Trim().ToUpperInvariant();
        if (await _dbContext.Courses.AnyAsync(c => c.CourseCode == codeUpper && c.CourseId != model.CourseId, ct))
        {
            return (false, $"Course with code '{codeUpper}' is already registered.");
        }

        course.DepartmentId = model.DepartmentId;
        course.CourseCode = codeUpper;
        course.CourseTitle = model.CourseTitle.Trim();
        course.Credits = model.Credits;
        course.SemesterNumber = model.SemesterNumber;
        course.CourseType = model.CourseType;
        course.IsActive = model.IsActive;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Course",
            "Course",
            course.CourseId.ToString(),
            course.CourseCode,
            $"Updated course {course.CourseCode}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleCourseStatusAsync(int id, CancellationToken ct = default)
    {
        var course = await _dbContext.Courses.FirstOrDefaultAsync(c => c.CourseId == id, ct);
        if (course == null) return (false, "Course not found.");

        course.IsActive = !course.IsActive;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            course.IsActive ? "Activate" : "Deactivate",
            "Course",
            "Course",
            course.CourseId.ToString(),
            course.CourseCode,
            $"Course {course.CourseCode} set to {(course.IsActive ? "Active" : "Inactive")}",
            ct);

        return (true, null);
    }
    #endregion

    #region Sections
    public async Task<IEnumerable<SectionItemViewModel>> GetSectionsAsync(int? departmentId = null, int? semesterId = null, CancellationToken ct = default)
    {
        var query = _dbContext.Sections.AsNoTracking();
        if (departmentId.HasValue) query = query.Where(s => s.DepartmentId == departmentId.Value);
        if (semesterId.HasValue) query = query.Where(s => s.SemesterId == semesterId.Value);

        return await query
            .Select(s => new SectionItemViewModel
            {
                SectionId = s.SectionId,
                SectionName = s.SectionName,
                DepartmentId = s.DepartmentId,
                DepartmentCode = s.Department.Code,
                SemesterId = s.SemesterId,
                SemesterTitle = s.Semester.Title,
                Batch = s.Semester.Batch,
                ClassRepresentativeUserId = s.ClassRepresentativeUserId,
                ClassRepresentativeName = s.ClassRepresentative != null ? s.ClassRepresentative.FullName : null,
                StudentsCount = s.Students.Count,
                OfferingsCount = s.CourseOfferings.Count,
                IsActive = s.IsActive
            })
            .OrderBy(s => s.DepartmentCode)
            .ThenBy(s => s.SectionName)
            .ToListAsync(ct);
    }

    public async Task<Section?> GetSectionByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Sections
            .Include(s => s.Department)
            .Include(s => s.Semester)
            .Include(s => s.ClassRepresentative)
            .FirstOrDefaultAsync(s => s.SectionId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateSectionAsync(SectionCreateEditViewModel model, CancellationToken ct = default)
    {
        var nameClean = model.SectionName.Trim().ToUpperInvariant();
        if (await _dbContext.Sections.AnyAsync(s => s.DepartmentId == model.DepartmentId && s.SemesterId == model.SemesterId && s.SectionName == nameClean, ct))
        {
            return (false, $"A section named '{nameClean}' already exists for this department and semester.");
        }

        var section = new Section
        {
            DepartmentId = model.DepartmentId,
            SemesterId = model.SemesterId,
            SectionName = nameClean,
            ClassRepresentativeUserId = model.ClassRepresentativeUserId,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Sections.Add(section);
        await _dbContext.SaveChangesAsync(ct);

        if (model.ClassRepresentativeUserId.HasValue)
        {
            await EnsureClassRepresentativeRoleAsync(model.ClassRepresentativeUserId.Value);
        }

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "Section",
            "Section",
            section.SectionId.ToString(),
            section.SectionName,
            $"Created section {section.SectionName}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateSectionAsync(SectionCreateEditViewModel model, CancellationToken ct = default)
    {
        var section = await _dbContext.Sections.FirstOrDefaultAsync(s => s.SectionId == model.SectionId, ct);
        if (section == null) return (false, "Section not found.");

        var nameClean = model.SectionName.Trim().ToUpperInvariant();
        if (await _dbContext.Sections.AnyAsync(s => s.DepartmentId == model.DepartmentId && s.SemesterId == model.SemesterId && s.SectionName == nameClean && s.SectionId != model.SectionId, ct))
        {
            return (false, $"A section named '{nameClean}' already exists for this department and semester.");
        }

        section.DepartmentId = model.DepartmentId;
        section.SemesterId = model.SemesterId;
        section.SectionName = nameClean;
        section.IsActive = model.IsActive;

        if (section.ClassRepresentativeUserId != model.ClassRepresentativeUserId)
        {
            section.ClassRepresentativeUserId = model.ClassRepresentativeUserId;
            if (model.ClassRepresentativeUserId.HasValue)
            {
                await EnsureClassRepresentativeRoleAsync(model.ClassRepresentativeUserId.Value);
            }
        }

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Section",
            "Section",
            section.SectionId.ToString(),
            section.SectionName,
            $"Updated section {section.SectionName}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> AssignClassRepresentativeAsync(int sectionId, int? studentUserId, CancellationToken ct = default)
    {
        var section = await _dbContext.Sections.FirstOrDefaultAsync(s => s.SectionId == sectionId, ct);
        if (section == null) return (false, "Section not found.");

        if (studentUserId.HasValue)
        {
            var user = await _userManager.FindByIdAsync(studentUserId.Value.ToString());
            if (user == null) return (false, "Student account not found.");

            section.ClassRepresentativeUserId = studentUserId.Value;
            await EnsureClassRepresentativeRoleAsync(studentUserId.Value);
        }
        else
        {
            section.ClassRepresentativeUserId = null;
        }

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "AssignCR",
            "Section",
            "Section",
            section.SectionId.ToString(),
            section.SectionName,
            studentUserId.HasValue ? $"Assigned CR (User ID: {studentUserId.Value}) to Section {section.SectionName} (BR-08)" : $"Removed CR from Section {section.SectionName}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleSectionStatusAsync(int id, CancellationToken ct = default)
    {
        var section = await _dbContext.Sections.FirstOrDefaultAsync(s => s.SectionId == id, ct);
        if (section == null) return (false, "Section not found.");

        section.IsActive = !section.IsActive;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            section.IsActive ? "Activate" : "Deactivate",
            "Section",
            "Section",
            section.SectionId.ToString(),
            section.SectionName,
            $"Section {section.SectionName} set to {(section.IsActive ? "Active" : "Inactive")}",
            ct);

        return (true, null);
    }

    private async Task EnsureClassRepresentativeRoleAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user != null)
        {
            if (!await _userManager.IsInRoleAsync(user, "ClassRepresentative"))
            {
                await _userManager.AddToRoleAsync(user, "ClassRepresentative");
            }
            if (user.Role != "cr")
            {
                user.Role = "cr";
                await _userManager.UpdateAsync(user);
            }
        }
    }
    #endregion

    #region Teachers
    public async Task<IEnumerable<TeacherItemViewModel>> GetTeachersAsync(int? departmentId = null, CancellationToken ct = default)
    {
        var query = _dbContext.Teachers.Include(t => t.User).Include(t => t.Department).AsNoTracking();
        if (departmentId.HasValue) query = query.Where(t => t.DepartmentId == departmentId.Value);

        return await query
            .Select(t => new TeacherItemViewModel
            {
                TeacherId = t.TeacherId,
                UserId = t.UserId,
                FullName = t.User.FullName,
                Email = t.User.Email ?? string.Empty,
                LecturerInitials = t.LecturerInitials ?? t.User.Initials,
                Designation = t.Designation,
                DepartmentCode = t.Department.Code,
                OfficeRoom = t.OfficeRoom,
                Status = t.Status,
                IsUserActive = t.User.IsActive,
                PrimaryOfferingsCount = t.PrimaryOfferings.Count(po => po.IsActive)
            })
            .OrderBy(t => t.DepartmentCode)
            .ThenBy(t => t.FullName)
            .ToListAsync(ct);
    }

    public async Task<Teacher?> GetTeacherByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Teachers
            .Include(t => t.User)
            .Include(t => t.Department)
            .FirstOrDefaultAsync(t => t.TeacherId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateTeacherAsync(TeacherCreateViewModel model, CancellationToken ct = default)
    {
        var emailLower = model.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(emailLower) != null)
        {
            return (false, $"An account with email '{emailLower}' already exists.");
        }

        if (!await _dbContext.Departments.AnyAsync(d => d.DepartmentId == model.DepartmentId, ct))
        {
            return (false, "Specified department does not exist.");
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync<(bool Success, string? Error)>(async () =>
        {
            await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                var user = new ApplicationUser
                {
                    UserName = emailLower,
                    Email = emailLower,
                    FullName = model.FullName.Trim(),
                    Initials = model.Initials?.Trim().ToUpperInvariant(),
                    Role = "teacher",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var userResult = await _userManager.CreateAsync(user, model.Password);
                if (!userResult.Succeeded)
                {
                    await tx.RollbackAsync(ct);
                    return (false, string.Join("; ", userResult.Errors.Select(e => e.Description)));
                }

                var roleResult = await _userManager.AddToRoleAsync(user, "Teacher");
                if (!roleResult.Succeeded)
                {
                    await tx.RollbackAsync(ct);
                    return (false, string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                }

                var teacher = new Teacher
                {
                    UserId = user.Id,
                    DepartmentId = model.DepartmentId,
                    Designation = model.Designation.Trim(),
                    LecturerInitials = model.Initials?.Trim().ToUpperInvariant(),
                    OfficeRoom = model.OfficeRoom?.Trim(),
                    Status = "Active",
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.Teachers.Add(teacher);
                await _dbContext.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                await _auditService.LogEventAsync(
                    _currentUserService.UserId,
                    _currentUserService.FullName ?? "Administrator",
                    "Administrator",
                    "Create",
                    "Teacher",
                    "Teacher",
                    teacher.TeacherId.ToString(),
                    user.Email,
                    $"Created teacher profile for {user.FullName} ({teacher.Designation}) in Dept ID {teacher.DepartmentId}",
                    ct);

                return (true, null);
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Transaction failed creating teacher {Email}", model.Email);
                return (false, "An error occurred while creating the teacher account: " + ex.Message);
            }
        });
    }

    public async Task<(bool Success, string? Error)> UpdateTeacherAsync(TeacherEditViewModel model, CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TeacherId == model.TeacherId, ct);

        if (teacher == null) return (false, "Teacher not found.");

        teacher.DepartmentId = model.DepartmentId;
        teacher.Designation = model.Designation.Trim();
        teacher.LecturerInitials = model.Initials?.Trim().ToUpperInvariant();
        teacher.OfficeRoom = model.OfficeRoom?.Trim();
        teacher.Status = model.Status;

        teacher.User.FullName = model.FullName.Trim();
        teacher.User.Initials = model.Initials?.Trim().ToUpperInvariant();
        teacher.User.IsActive = model.IsUserActive;
        teacher.User.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Teacher",
            "Teacher",
            teacher.TeacherId.ToString(),
            teacher.User.Email,
            $"Updated teacher {teacher.User.FullName} status to {teacher.Status}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleTeacherStatusAsync(int id, CancellationToken ct = default)
    {
        var teacher = await _dbContext.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TeacherId == id, ct);

        if (teacher == null) return (false, "Teacher not found.");

        // Soft deactivation: preserve historical teaching records
        if (teacher.Status == "Active")
        {
            teacher.Status = "On leave";
            teacher.User.IsActive = false;
        }
        else
        {
            teacher.Status = "Active";
            teacher.User.IsActive = true;
        }

        teacher.User.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            teacher.Status == "Active" ? "Activate" : "Deactivate",
            "Teacher",
            "Teacher",
            teacher.TeacherId.ToString(),
            teacher.User.Email,
            $"Teacher {teacher.User.FullName} set to {teacher.Status} (Account active: {teacher.User.IsActive})",
            ct);

        return (true, null);
    }
    #endregion

    #region Students
    public async Task<IEnumerable<StudentItemViewModel>> GetStudentsAsync(int? sectionId = null, int? departmentId = null, CancellationToken ct = default)
    {
        var query = _dbContext.Students
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.Section)
                .ThenInclude(sec => sec.Semester)
            .AsNoTracking();

        if (sectionId.HasValue) query = query.Where(s => s.SectionId == sectionId.Value);
        if (departmentId.HasValue) query = query.Where(s => s.DepartmentId == departmentId.Value);

        return await query
            .Select(s => new StudentItemViewModel
            {
                StudentId = s.StudentId,
                UserId = s.UserId,
                StudentIdNumber = s.StudentIdNumber,
                FullName = s.User.FullName,
                Email = s.User.Email ?? string.Empty,
                DepartmentCode = s.Department.Code,
                SectionName = s.Section.SectionName,
                Batch = s.Section.Semester.Batch,
                EnrollmentSession = s.EnrollmentSession,
                Status = s.Status,
                IsUserActive = s.User.IsActive,
                EnrolledCoursesCount = s.Enrollments.Count
            })
            .OrderBy(s => s.StudentIdNumber)
            .ToListAsync(ct);
    }

    public async Task<Student?> GetStudentByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Students
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.Section)
            .Include(s => s.Semester)
            .FirstOrDefaultAsync(s => s.StudentId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateStudentAsync(StudentCreateViewModel model, CancellationToken ct = default)
    {
        var emailLower = model.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(emailLower) != null)
        {
            return (false, $"An account with email '{emailLower}' already exists.");
        }

        var rollClean = model.StudentIdNumber.Trim();
        if (await _dbContext.Students.AnyAsync(s => s.StudentIdNumber == rollClean, ct))
        {
            return (false, $"Student ID / Roll number '{rollClean}' is already registered.");
        }

        if (!await _dbContext.Sections.AnyAsync(sec => sec.SectionId == model.SectionId, ct))
        {
            return (false, "Specified academic section does not exist.");
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync<(bool Success, string? Error)>(async () =>
        {
            await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                var user = new ApplicationUser
                {
                    UserName = emailLower,
                    Email = emailLower,
                    FullName = model.FullName.Trim(),
                    Role = "student",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var userResult = await _userManager.CreateAsync(user, model.Password);
                if (!userResult.Succeeded)
                {
                    await tx.RollbackAsync(ct);
                    return (false, string.Join("; ", userResult.Errors.Select(e => e.Description)));
                }

                var roleResult = await _userManager.AddToRoleAsync(user, "Student");
                if (!roleResult.Succeeded)
                {
                    await tx.RollbackAsync(ct);
                    return (false, string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                }

                var student = new Student
                {
                    UserId = user.Id,
                    StudentIdNumber = rollClean,
                    DepartmentId = model.DepartmentId,
                    SemesterId = model.SemesterId,
                    SectionId = model.SectionId,
                    EnrollmentSession = model.EnrollmentSession.Trim(),
                    Status = "Active",
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.Students.Add(student);
                await _dbContext.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                await _auditService.LogEventAsync(
                    _currentUserService.UserId,
                    _currentUserService.FullName ?? "Administrator",
                    "Administrator",
                    "Create",
                    "Student",
                    "Student",
                    student.StudentId.ToString(),
                    student.StudentIdNumber,
                    $"Created student profile for {user.FullName} (Roll: {student.StudentIdNumber})",
                    ct);

                return (true, null);
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Transaction failed creating student {Email}", model.Email);
                return (false, "An error occurred while creating student: " + ex.Message);
            }
        });
    }

    public async Task<(bool Success, string? Error)> UpdateStudentAsync(StudentEditViewModel model, CancellationToken ct = default)
    {
        var student = await _dbContext.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.StudentId == model.StudentId, ct);

        if (student == null) return (false, "Student not found.");

        var rollClean = model.StudentIdNumber.Trim();
        if (await _dbContext.Students.AnyAsync(s => s.StudentIdNumber == rollClean && s.StudentId != model.StudentId, ct))
        {
            return (false, $"Student ID / Roll number '{rollClean}' is already registered.");
        }

        student.StudentIdNumber = rollClean;
        student.DepartmentId = model.DepartmentId;
        student.SemesterId = model.SemesterId;
        student.SectionId = model.SectionId;
        student.EnrollmentSession = model.EnrollmentSession.Trim();
        student.Status = model.Status;

        student.User.FullName = model.FullName.Trim();
        student.User.IsActive = model.IsUserActive;
        student.User.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Student",
            "Student",
            student.StudentId.ToString(),
            student.StudentIdNumber,
            $"Updated student {student.StudentIdNumber} - {student.User.FullName}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleStudentStatusAsync(int id, CancellationToken ct = default)
    {
        var student = await _dbContext.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.StudentId == id, ct);

        if (student == null) return (false, "Student not found.");

        // Soft deactivation: preserve historical enrollment and submissions
        if (student.Status == "Active")
        {
            student.Status = "Inactive";
            student.User.IsActive = false;
        }
        else
        {
            student.Status = "Active";
            student.User.IsActive = true;
        }

        student.User.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            student.Status == "Active" ? "Activate" : "Deactivate",
            "Student",
            "Student",
            student.StudentId.ToString(),
            student.StudentIdNumber,
            $"Student {student.StudentIdNumber} set to {student.Status}",
            ct);

        return (true, null);
    }
    #endregion

    #region Rooms & Laboratories
    public async Task<IEnumerable<RoomItemViewModel>> GetRoomsAsync(string? type = null, CancellationToken ct = default)
    {
        var query = _dbContext.Rooms.AsNoTracking();
        if (!string.IsNullOrEmpty(type))
        {
            query = query.Where(r => r.Type == type);
        }

        return await query
            .Select(r => new RoomItemViewModel
            {
                RoomId = r.RoomId,
                RoomNumber = r.RoomNumber,
                Building = r.Building,
                Type = r.Type,
                Capacity = r.Capacity,
                IsAvailable = r.IsAvailable,
                SchedulesCount = r.ClassSchedules.Count
            })
            .OrderBy(r => r.RoomNumber)
            .ToListAsync(ct);
    }

    public async Task<Room?> GetRoomByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateRoomAsync(RoomCreateEditViewModel model, CancellationToken ct = default)
    {
        var roomClean = model.RoomNumber.Trim();
        var roomUpper = roomClean.ToUpperInvariant();
        if (await _dbContext.Rooms.AnyAsync(r => r.RoomNumber.ToUpper() == roomUpper, ct))
        {
            return (false, $"Room number / code '{roomClean}' is already registered.");
        }

        if (model.Capacity <= 0)
        {
            return (false, "Room capacity must be greater than zero.");
        }

        var room = new Room
        {
            RoomNumber = roomClean,
            Building = model.Building.Trim(),
            Type = model.Type.Trim(),
            Capacity = model.Capacity,
            IsAvailable = model.IsAvailable,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Rooms.Add(room);
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Create",
            "Room",
            "Room",
            room.RoomId.ToString(),
            room.RoomNumber,
            $"Created {room.Type}: {room.RoomNumber} in {room.Building} (Capacity: {room.Capacity})",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateRoomAsync(RoomCreateEditViewModel model, CancellationToken ct = default)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomId == model.RoomId, ct);
        if (room == null) return (false, "Room not found.");

        var roomClean = model.RoomNumber.Trim();
        var roomUpper = roomClean.ToUpperInvariant();
        if (await _dbContext.Rooms.AnyAsync(r => r.RoomNumber.ToUpper() == roomUpper && r.RoomId != model.RoomId, ct))
        {
            return (false, $"Room number / code '{roomClean}' is already registered.");
        }

        if (model.Capacity <= 0)
        {
            return (false, "Room capacity must be greater than zero.");
        }

        room.RoomNumber = roomClean;
        room.Building = model.Building.Trim();
        room.Type = model.Type.Trim();
        room.Capacity = model.Capacity;
        room.IsAvailable = model.IsAvailable;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Update",
            "Room",
            "Room",
            room.RoomId.ToString(),
            room.RoomNumber,
            $"Updated room {room.RoomNumber}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleRoomStatusAsync(int id, CancellationToken ct = default)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomId == id, ct);
        if (room == null) return (false, "Room not found.");

        // Soft deactivation: preserves historical class routine and reservation references
        room.IsAvailable = !room.IsAvailable;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            room.IsAvailable ? "Activate" : "Deactivate",
            "Room",
            "Room",
            room.RoomId.ToString(),
            room.RoomNumber,
            $"Room {room.RoomNumber} set to {(room.IsAvailable ? "Available" : "Unavailable")}",
            ct);

        return (true, null);
    }
    #endregion

    #region Teacher Assignments (CourseOfferings)
    public async Task<IEnumerable<CourseOfferingItemViewModel>> GetCourseOfferingsAsync(int? semesterId = null, int? departmentId = null, int? sectionId = null, CancellationToken ct = default)
    {
        var query = _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Semester)
            .Include(co => co.Section)
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .AsNoTracking();

        if (semesterId.HasValue) query = query.Where(co => co.SemesterId == semesterId.Value);
        if (sectionId.HasValue) query = query.Where(co => co.SectionId == sectionId.Value);
        if (departmentId.HasValue) query = query.Where(co => co.Course.DepartmentId == departmentId.Value);

        return await query
            .Select(co => new CourseOfferingItemViewModel
            {
                OfferingId = co.OfferingId,
                CourseId = co.CourseId,
                CourseCode = co.Course.CourseCode,
                CourseTitle = co.Course.CourseTitle,
                Credits = co.Course.Credits,
                SemesterId = co.SemesterId,
                SemesterTitle = co.Semester.Title,
                Batch = co.Semester.Batch,
                SectionId = co.SectionId,
                SectionName = co.Section.SectionName,
                PrimaryTeacherId = co.PrimaryTeacherId,
                PrimaryTeacherName = co.PrimaryTeacher.User.FullName,
                MaxStudents = co.MaxStudents,
                EnrolledStudentsCount = co.Enrollments.Count,
                IsActive = co.IsActive
            })
            .OrderBy(co => co.CourseCode)
            .ThenBy(co => co.SectionName)
            .ToListAsync(ct);
    }

    public async Task<CourseOffering?> GetCourseOfferingByIdAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Semester)
            .Include(co => co.Section)
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(co => co.OfferingId == id, ct);
    }

    public async Task<(bool Success, string? Error)> CreateCourseOfferingAsync(CourseOfferingCreateEditViewModel model, CancellationToken ct = default)
    {
        if (model.MaxStudents <= 0)
        {
            return (false, "Maximum student capacity must be greater than zero.");
        }

        var course = await _dbContext.Courses.FirstOrDefaultAsync(c => c.CourseId == model.CourseId, ct);
        if (course == null || !course.IsActive)
        {
            return (false, "The selected course is inactive or does not exist.");
        }

        var semester = await _dbContext.Semesters.FirstOrDefaultAsync(s => s.SemesterId == model.SemesterId, ct);
        if (semester == null)
        {
            return (false, "The selected semester does not exist.");
        }

        var section = await _dbContext.Sections.FirstOrDefaultAsync(s => s.SectionId == model.SectionId, ct);
        if (section == null || !section.IsActive)
        {
            return (false, "The selected section is inactive or does not exist.");
        }

        if (section.SemesterId != model.SemesterId)
        {
            return (false, "The selected section does not belong to the chosen semester.");
        }

        // Verify teacher is active
        var teacher = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.TeacherId == model.PrimaryTeacherId, ct);
        if (teacher == null || teacher.Status != "Active")
        {
            return (false, "The selected teacher is not active or does not exist.");
        }

        // Check uniqueness: UQ_CourseOfferings_Course_Sem_Sec
        if (await _dbContext.CourseOfferings.AnyAsync(co => co.CourseId == model.CourseId && co.SemesterId == model.SemesterId && co.SectionId == model.SectionId, ct))
        {
            return (false, "An offering for this Course, Semester, and Section already exists.");
        }

        var offering = new CourseOffering
        {
            CourseId = model.CourseId,
            SemesterId = model.SemesterId,
            SectionId = model.SectionId,
            PrimaryTeacherId = model.PrimaryTeacherId,
            MaxStudents = model.MaxStudents,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.CourseOfferings.Add(offering);
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "AssignTeacher",
            "CourseOffering",
            "CourseOffering",
            offering.OfferingId.ToString(),
            $"Course #{offering.CourseId} -> Teacher #{offering.PrimaryTeacherId}",
            $"Assigned Teacher #{offering.PrimaryTeacherId} to Course #{offering.CourseId} in Section #{offering.SectionId}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateCourseOfferingAsync(CourseOfferingCreateEditViewModel model, CancellationToken ct = default)
    {
        if (model.MaxStudents <= 0)
        {
            return (false, "Maximum student capacity must be greater than zero.");
        }

        var offering = await _dbContext.CourseOfferings.FirstOrDefaultAsync(co => co.OfferingId == model.OfferingId, ct);
        if (offering == null) return (false, "Course offering not found.");

        var course = await _dbContext.Courses.FirstOrDefaultAsync(c => c.CourseId == model.CourseId, ct);
        if (course == null || !course.IsActive)
        {
            return (false, "The selected course is inactive or does not exist.");
        }

        var section = await _dbContext.Sections.FirstOrDefaultAsync(s => s.SectionId == model.SectionId, ct);
        if (section == null || !section.IsActive || section.SemesterId != model.SemesterId)
        {
            return (false, "The selected section is invalid, inactive, or does not belong to the chosen semester.");
        }

        if (await _dbContext.CourseOfferings.AnyAsync(co => co.CourseId == model.CourseId && co.SemesterId == model.SemesterId && co.SectionId == model.SectionId && co.OfferingId != model.OfferingId, ct))
        {
            return (false, "An offering for this Course, Semester, and Section already exists.");
        }

        var teacher = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.TeacherId == model.PrimaryTeacherId, ct);
        if (teacher == null || teacher.Status != "Active")
        {
            return (false, "The selected teacher is not active or does not exist.");
        }

        offering.CourseId = model.CourseId;
        offering.SemesterId = model.SemesterId;
        offering.SectionId = model.SectionId;
        offering.PrimaryTeacherId = model.PrimaryTeacherId;
        offering.MaxStudents = model.MaxStudents;
        offering.IsActive = model.IsActive;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "UpdateOffering",
            "CourseOffering",
            "CourseOffering",
            offering.OfferingId.ToString(),
            $"Offering #{offering.OfferingId}",
            $"Updated course offering #{offering.OfferingId} primary teacher to #{offering.PrimaryTeacherId}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleCourseOfferingStatusAsync(int id, CancellationToken ct = default)
    {
        var offering = await _dbContext.CourseOfferings.FirstOrDefaultAsync(co => co.OfferingId == id, ct);
        if (offering == null) return (false, "Offering not found.");

        offering.IsActive = !offering.IsActive;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            offering.IsActive ? "Activate" : "Deactivate",
            "CourseOffering",
            "CourseOffering",
            offering.OfferingId.ToString(),
            $"Offering #{offering.OfferingId}",
            $"Course offering #{offering.OfferingId} set to {(offering.IsActive ? "Active" : "Inactive")}",
            ct);

        return (true, null);
    }
    #endregion

    #region Course Enrollments
    public async Task<IEnumerable<CourseEnrollmentItemViewModel>> GetEnrollmentsByOfferingAsync(int offeringId, CancellationToken ct = default)
    {
        return await _dbContext.CourseEnrollments
            .Include(ce => ce.Student).ThenInclude(s => s.User)
            .Include(ce => ce.CourseOffering).ThenInclude(co => co.Course)
            .Include(ce => ce.CourseOffering).ThenInclude(co => co.Section)
            .Where(ce => ce.OfferingId == offeringId)
            .AsNoTracking()
            .Select(ce => new CourseEnrollmentItemViewModel
            {
                EnrollmentId = ce.EnrollmentId,
                StudentId = ce.StudentId,
                StudentIdNumber = ce.Student.StudentIdNumber,
                StudentName = ce.Student.User.FullName,
                OfferingId = ce.OfferingId,
                CourseCode = ce.CourseOffering.Course.CourseCode,
                CourseTitle = ce.CourseOffering.Course.CourseTitle,
                SectionName = ce.CourseOffering.Section.SectionName,
                EnrolledAt = ce.EnrolledAt,
                Status = ce.Status
            })
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<CourseEnrollmentItemViewModel>> GetEnrollmentsByStudentAsync(int studentId, CancellationToken ct = default)
    {
        return await _dbContext.CourseEnrollments
            .Include(ce => ce.Student).ThenInclude(s => s.User)
            .Include(ce => ce.CourseOffering).ThenInclude(co => co.Course)
            .Include(ce => ce.CourseOffering).ThenInclude(co => co.Section)
            .Where(ce => ce.StudentId == studentId)
            .AsNoTracking()
            .Select(ce => new CourseEnrollmentItemViewModel
            {
                EnrollmentId = ce.EnrollmentId,
                StudentId = ce.StudentId,
                StudentIdNumber = ce.Student.StudentIdNumber,
                StudentName = ce.Student.User.FullName,
                OfferingId = ce.OfferingId,
                CourseCode = ce.CourseOffering.Course.CourseCode,
                CourseTitle = ce.CourseOffering.Course.CourseTitle,
                SectionName = ce.CourseOffering.Section.SectionName,
                EnrolledAt = ce.EnrolledAt,
                Status = ce.Status
            })
            .ToListAsync(ct);
    }

    public async Task<(bool Success, string? Error)> EnrollStudentAsync(int offeringId, int studentId, CancellationToken ct = default)
    {
        var student = await _dbContext.Students.FirstOrDefaultAsync(s => s.StudentId == studentId, ct);
        if (student == null || student.Status != "Active")
        {
            return (false, "Student not found or student is not active.");
        }

        var offering = await _dbContext.CourseOfferings
            .Include(co => co.Enrollments)
            .FirstOrDefaultAsync(co => co.OfferingId == offeringId, ct);

        if (offering == null || !offering.IsActive)
        {
            return (false, "Course offering not found or offering is inactive.");
        }

        // BR-09: Prevent duplicate active enrollment (UQ_CourseEnrollments_Student_Offering)
        var existingEnrollment = await _dbContext.CourseEnrollments
            .FirstOrDefaultAsync(ce => ce.OfferingId == offeringId && ce.StudentId == studentId, ct);
        if (existingEnrollment != null && existingEnrollment.Status == "Enrolled")
        {
            return (false, "This student is already enrolled in this course offering.");
        }

        // Capacity check (active Enrolled students only)
        var activeEnrolledCount = offering.Enrollments.Count(e => e.Status == "Enrolled");
        if (activeEnrolledCount >= offering.MaxStudents)
        {
            return (false, $"Enrollment capacity ({offering.MaxStudents}) reached for this offering.");
        }

        CourseEnrollment enrollment;
        if (existingEnrollment != null)
        {
            existingEnrollment.Status = "Enrolled";
            existingEnrollment.EnrolledAt = DateTime.UtcNow;
            enrollment = existingEnrollment;
        }
        else
        {
            enrollment = new CourseEnrollment
            {
                OfferingId = offeringId,
                StudentId = studentId,
                Status = "Enrolled",
                EnrolledAt = DateTime.UtcNow
            };
            _dbContext.CourseEnrollments.Add(enrollment);
        }

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "Enroll",
            "CourseEnrollment",
            "CourseEnrollment",
            enrollment.EnrollmentId.ToString(),
            $"Student #{studentId} -> Offering #{offeringId}",
            $"Enrolled student #{studentId} ({student.StudentIdNumber}) in offering #{offeringId}",
            ct);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DropEnrollmentAsync(int enrollmentId, CancellationToken ct = default)
    {
        var enrollment = await _dbContext.CourseEnrollments.FirstOrDefaultAsync(ce => ce.EnrollmentId == enrollmentId, ct);
        if (enrollment == null) return (false, "Enrollment record not found.");

        if (enrollment.Status == "Dropped")
        {
            return (true, null);
        }

        // Preserve historical enrollment traceability rather than hard-deleting
        enrollment.Status = "Dropped";
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            _currentUserService.UserId,
            _currentUserService.FullName ?? "Administrator",
            "Administrator",
            "DropEnrollment",
            "CourseEnrollment",
            "CourseEnrollment",
            enrollmentId.ToString(),
            $"Enrollment #{enrollmentId}",
            $"Dropped enrollment #{enrollmentId} (Student #{enrollment.StudentId}, Offering #{enrollment.OfferingId})",
            ct);

        return (true, null);
    }
    #endregion
}
