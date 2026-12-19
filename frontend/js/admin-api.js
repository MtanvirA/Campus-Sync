// ============================================================================
// Campus Sync - Centralized Admin API Module (Phase 4B)
// Encapsulates all Administrative REST calls to the ASP.NET Core backend.
// Uses window.ApiClient for CSRF tokens, cookie credentials, and error handling.
// ============================================================================

(function (window) {
  if (!window.ApiClient) {
    console.error("ApiClient must be loaded before AdminApi.");
  }

  const AdminApi = {
    // ------------------------------------------------------------------------
    // Dashboard
    // ------------------------------------------------------------------------
    async getDashboard() {
      const res = await window.ApiClient.get("/Admin/Api/Dashboard");
      return res && res.data ? res.data : res;
    },

    // ------------------------------------------------------------------------
    // User Accounts
    // ------------------------------------------------------------------------
    async getUsers() {
      const res = await window.ApiClient.get("/Admin/Api/Users");
      return (res && res.data) || [];
    },

    async createUser(payload) {
      return await window.ApiClient.post("/Admin/Api/Users/Create", payload);
    },

    async toggleUserStatus(userId) {
      return await window.ApiClient.post("/Admin/Api/Users/ToggleStatus", { id: userId });
    },

    // ------------------------------------------------------------------------
    // Teachers / Faculty
    // ------------------------------------------------------------------------
    async getTeachers(departmentId = null) {
      const qs = departmentId ? `?departmentId=${encodeURIComponent(departmentId)}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Teachers${qs}`);
      return (res && res.data) || [];
    },

    async createTeacher(payload) {
      return await window.ApiClient.post("/Admin/Api/Teachers/Create", payload);
    },

    async updateTeacher(payload) {
      return await window.ApiClient.post("/Admin/Api/Teachers/Update", payload);
    },

    async toggleTeacherStatus(teacherId) {
      return await window.ApiClient.post("/Admin/Api/Teachers/ToggleStatus", { id: teacherId });
    },

    // ------------------------------------------------------------------------
    // Students
    // ------------------------------------------------------------------------
    async getStudents(sectionId = null, departmentId = null) {
      const params = new URLSearchParams();
      if (sectionId) params.append("sectionId", sectionId);
      if (departmentId) params.append("departmentId", departmentId);
      const qs = params.toString() ? `?${params.toString()}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Students${qs}`);
      return (res && res.data) || [];
    },

    async createStudent(payload) {
      return await window.ApiClient.post("/Admin/Api/Students/Create", payload);
    },

    async updateStudent(payload) {
      return await window.ApiClient.post("/Admin/Api/Students/Update", payload);
    },

    async toggleStudentStatus(studentId) {
      return await window.ApiClient.post("/Admin/Api/Students/ToggleStatus", { id: studentId });
    },

    // ------------------------------------------------------------------------
    // Departments
    // ------------------------------------------------------------------------
    async getDepartments() {
      const res = await window.ApiClient.get("/Admin/Api/Departments");
      return (res && res.data) || [];
    },

    async createDepartment(payload) {
      return await window.ApiClient.post("/Admin/Api/Departments/Create", payload);
    },

    async updateDepartment(payload) {
      return await window.ApiClient.post("/Admin/Api/Departments/Update", payload);
    },

    async toggleDepartmentStatus(departmentId) {
      return await window.ApiClient.post("/Admin/Api/Departments/ToggleStatus", { id: departmentId });
    },

    // ------------------------------------------------------------------------
    // Semesters
    // ------------------------------------------------------------------------
    async getSemesters() {
      const res = await window.ApiClient.get("/Admin/Api/Semesters");
      return (res && res.data) || [];
    },

    async createSemester(payload) {
      return await window.ApiClient.post("/Admin/Api/Semesters/Create", payload);
    },

    async updateSemester(payload) {
      return await window.ApiClient.post("/Admin/Api/Semesters/Update", payload);
    },

    async activateSemester(semesterId) {
      return await window.ApiClient.post("/Admin/Api/Semesters/Activate", { id: semesterId });
    },

    // ------------------------------------------------------------------------
    // Courses
    // ------------------------------------------------------------------------
    async getCourses(departmentId = null) {
      const qs = departmentId ? `?departmentId=${encodeURIComponent(departmentId)}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Courses${qs}`);
      return (res && res.data) || [];
    },

    async createCourse(payload) {
      return await window.ApiClient.post("/Admin/Api/Courses/Create", payload);
    },

    async updateCourse(payload) {
      return await window.ApiClient.post("/Admin/Api/Courses/Update", payload);
    },

    async toggleCourseStatus(courseId) {
      return await window.ApiClient.post("/Admin/Api/Courses/ToggleStatus", { id: courseId });
    },

    // ------------------------------------------------------------------------
    // Sections & CR Assignment
    // ------------------------------------------------------------------------
    async getSections(departmentId = null, semesterId = null) {
      const params = new URLSearchParams();
      if (departmentId) params.append("departmentId", departmentId);
      if (semesterId) params.append("semesterId", semesterId);
      const qs = params.toString() ? `?${params.toString()}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Sections${qs}`);
      return (res && res.data) || [];
    },

    async createSection(payload) {
      return await window.ApiClient.post("/Admin/Api/Sections/Create", payload);
    },

    async updateSection(payload) {
      return await window.ApiClient.post("/Admin/Api/Sections/Update", payload);
    },

    async assignCr(sectionId, studentUserId) {
      return await window.ApiClient.post("/Admin/Api/Sections/AssignCR", { sectionId, studentUserId });
    },

    async toggleSectionStatus(sectionId) {
      return await window.ApiClient.post("/Admin/Api/Sections/ToggleStatus", { id: sectionId });
    },

    // ------------------------------------------------------------------------
    // Rooms & Laboratories
    // ------------------------------------------------------------------------
    async getRooms(type = null) {
      const qs = type ? `?type=${encodeURIComponent(type)}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Rooms${qs}`);
      return (res && res.data) || [];
    },

    async createRoom(payload) {
      return await window.ApiClient.post("/Admin/Api/Rooms/Create", payload);
    },

    async updateRoom(payload) {
      return await window.ApiClient.post("/Admin/Api/Rooms/Update", payload);
    },

    async toggleRoomStatus(roomId) {
      return await window.ApiClient.post("/Admin/Api/Rooms/ToggleStatus", { id: roomId });
    },

    // ------------------------------------------------------------------------
    // Teacher Assignments (Course Offerings)
    // ------------------------------------------------------------------------
    async getOfferings(semesterId = null, departmentId = null, sectionId = null) {
      const params = new URLSearchParams();
      if (semesterId) params.append("semesterId", semesterId);
      if (departmentId) params.append("departmentId", departmentId);
      if (sectionId) params.append("sectionId", sectionId);
      const qs = params.toString() ? `?${params.toString()}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Offerings${qs}`);
      return (res && res.data) || [];
    },

    async createOffering(payload) {
      return await window.ApiClient.post("/Admin/Api/Offerings/Create", payload);
    },

    async updateOffering(payload) {
      return await window.ApiClient.post("/Admin/Api/Offerings/Update", payload);
    },

    async toggleOfferingStatus(offeringId) {
      return await window.ApiClient.post("/Admin/Api/Offerings/ToggleStatus", { id: offeringId });
    },

    // ------------------------------------------------------------------------
    // Enrollments
    // ------------------------------------------------------------------------
    async getEnrollments(offeringId = null, studentId = null) {
      const params = new URLSearchParams();
      if (offeringId) params.append("offeringId", offeringId);
      if (studentId) params.append("studentId", studentId);
      const qs = params.toString() ? `?${params.toString()}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Enrollments${qs}`);
      return (res && res.data) || [];
    },

    async createEnrollment(offeringId, studentId) {
      return await window.ApiClient.post("/Admin/Api/Enrollments/Create", { offeringId, studentId });
    },

    async dropEnrollment(enrollmentId) {
      return await window.ApiClient.post("/Admin/Api/Enrollments/Drop", { id: enrollmentId });
    },

    // ------------------------------------------------------------------------
    // Master Schedules
    // ------------------------------------------------------------------------
    async getSchedules(offeringId = null, roomId = null, teacherId = null, dayOfWeek = null) {
      const params = new URLSearchParams();
      if (offeringId) params.append("offeringId", offeringId);
      if (roomId) params.append("roomId", roomId);
      if (teacherId) params.append("teacherId", teacherId);
      if (dayOfWeek !== null && dayOfWeek !== undefined) params.append("dayOfWeek", dayOfWeek);
      const qs = params.toString() ? `?${params.toString()}` : "";
      const res = await window.ApiClient.get(`/Admin/Api/Schedules${qs}`);
      return (res && res.data) || [];
    },

    async createSchedule(payload) {
      return await window.ApiClient.post("/Admin/Api/Schedules/Create", payload);
    },

    async updateSchedule(payload) {
      return await window.ApiClient.post("/Admin/Api/Schedules/Update", payload);
    },

    // ------------------------------------------------------------------------
    // Reservations
    // ------------------------------------------------------------------------
    async getReservations() {
      const res = await window.ApiClient.get("/Admin/Api/Reservations");
      return (res && res.data) || [];
    },

    // ------------------------------------------------------------------------
    // Notices
    // ------------------------------------------------------------------------
    async getNotices() {
      const res = await window.ApiClient.get("/Admin/Api/Notices");
      return (res && res.data) || [];
    },

    async createNotice(payload) {
      return await window.ApiClient.post("/Admin/Api/Notices/Create", payload);
    },

    async deactivateNotice(noticeId) {
      return await window.ApiClient.post("/Admin/Api/Notices/Deactivate", { id: noticeId });
    },

    // ------------------------------------------------------------------------
    // Audit Logs
    // ------------------------------------------------------------------------
    async getAuditLogs() {
      const res = await window.ApiClient.get("/Admin/Api/AuditLogs");
      return (res && res.data) || [];
    }
  };

  window.AdminApi = AdminApi;
})(window);
