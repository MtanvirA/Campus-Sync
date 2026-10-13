// ============================================================================
// Campus Sync - Admin Frontend Controller (Phase 4B)
// Integrated with ASP.NET Core Backend via window.AdminApi and window.ApiClient.
// Handles real data fetching, loading/empty/error states, mutations, and search.
// ============================================================================

document.addEventListener("DOMContentLoaded", async () => {
  ensureAdminShell();
  loadAdminIcons();
  ensureAdminNotificationPopover();
  refreshAdminStyles();

  // Enforce Administrator role guard
  if (window.Auth) {
    const isAuthorized = await window.Auth.requireRole("Administrator");
    if (!isAuthorized) return;
  }

  const view = document.querySelector("[data-admin-view]")?.dataset.adminView;
  const body = document.querySelector("[data-admin-body]");
  if (!view || !body) return;

  const searchInput = document.querySelector("[data-table-search]");

  // --------------------------------------------------------------------------
  // Modal dialog helper
  // --------------------------------------------------------------------------
  function openAdminModal({ title, subtitle, formHtml, submitText = "Save", onSubmit, onOpen }) {
    let existing = document.getElementById("admin-action-dialog");
    if (existing) existing.remove();

    const dialog = document.createElement("dialog");
    dialog.id = "admin-action-dialog";
    dialog.className = "modern-dialog";
    dialog.innerHTML = `
      <h2>${title}</h2>
      ${subtitle ? `<p style="margin:0 0 16px 0; color:var(--color-text-secondary); font-size:12px;">${subtitle}</p>` : ''}
      <div id="admin-modal-error" style="display:none; padding:10px 12px; margin-bottom:14px; background:#fef2f2; border:1px solid #fecaca; border-radius:6px; color:#991b1b; font-size:12px;"></div>
      <form id="admin-modal-form" style="display:grid; gap:12px;">
        ${formHtml}
        <div class="dialog-actions" style="margin-top:16px; display:flex; justify-content:flex-end; gap:8px;">
          <button type="button" class="button secondary-button" id="admin-modal-cancel">Cancel</button>
          <button type="submit" class="button" id="admin-modal-submit">${submitText}</button>
        </div>
      </form>
    `;
    document.body.appendChild(dialog);

    const errorEl = dialog.querySelector("#admin-modal-error");
    const cancelBtn = dialog.querySelector("#admin-modal-cancel");
    const submitBtn = dialog.querySelector("#admin-modal-submit");
    const form = dialog.querySelector("#admin-modal-form");

    cancelBtn.addEventListener("click", () => {
      dialog.close();
      dialog.remove();
    });

    form.addEventListener("submit", async (e) => {
      e.preventDefault();
      errorEl.style.display = "none";
      errorEl.textContent = "";
      submitBtn.disabled = true;
      submitBtn.textContent = "Processing...";

      try {
        await onSubmit(form);
        dialog.close();
        dialog.remove();
      } catch (err) {
        console.warn("Modal submission error:", err);
        const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Operation failed.";
        errorEl.textContent = msg;
        errorEl.style.display = "block";
        submitBtn.disabled = false;
        submitBtn.textContent = submitText;
      }
    });

    dialog.showModal();
    if (typeof onOpen === "function") {
      try { onOpen(dialog, form); } catch (err) { console.error("Error in onOpen:", err); }
    }
  }

  // --------------------------------------------------------------------------
  // VIEW: AUDIT LOG
  // --------------------------------------------------------------------------
  if (view === "audit") {
    let cachedLogs = [];
    const categorySelect = document.querySelector("[data-audit-filter]");

    async function loadAuditLogs() {
      body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading audit records...</td></tr>';
      try {
        cachedLogs = await window.AdminApi.getAuditLogs();
        renderFilteredLogs();
      } catch (err) {
        console.error("Failed to load audit logs:", err);
        body.innerHTML = `<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load audit logs.</p><button class="button secondary-button" id="retry-audit-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-audit-btn")?.addEventListener("click", loadAuditLogs);
      }
    }

    function renderFilteredLogs() {
      const filterCategory = categorySelect ? categorySelect.value : "All";
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";

      let filtered = cachedLogs;
      if (filterCategory !== "All") {
        if (filterCategory === "User/Admin") {
          filtered = filtered.filter(l => l.role === "Administrator" || l.role === "Admin" || l.category === "User/Admin" || (l.action && l.action.toLowerCase().includes("user")));
        } else {
          filtered = filtered.filter(l => (l.category || "System") === filterCategory);
        }
      }

      if (q) {
        filtered = filtered.filter(l =>
          (l.action && l.action.toLowerCase().includes(q)) ||
          (l.actor && l.actor.toLowerCase().includes(q)) ||
          (l.target && l.target.toLowerCase().includes(q)) ||
          (l.details && l.details.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = `<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-text-muted);">No audit records found matching the active filter.</td></tr>`;
        return;
      }

      body.innerHTML = filtered.map((item) => {
        let catBadge = "info";
        if (item.category === "Reservation") catBadge = "success";
        else if (item.category === "Notice") catBadge = "warning";
        else if (item.category === "Assignment" || item.category === "Schedule") catBadge = "primary";
        else if (item.category === "System") catBadge = "danger";

        let roleBadgeStyle = "font-size:10px; padding:2px 6px; border-radius:4px; margin-left:4px; font-weight:600; background:#f1f5f9; color:var(--color-text-secondary);";
        const role = item.role || item.actorRole || "User";
        if (role === "Teacher") roleBadgeStyle = "font-size:10px; padding:2px 6px; border-radius:4px; margin-left:4px; font-weight:600; background:#eff6ff; color:#1d4ed8;";
        else if (role === "Student") roleBadgeStyle = "font-size:10px; padding:2px 6px; border-radius:4px; margin-left:4px; font-weight:600; background:#f0fdf4; color:#15803d;";
        else if (role === "ClassRepresentative" || role === "CR") roleBadgeStyle = "font-size:10px; padding:2px 6px; border-radius:4px; margin-left:4px; font-weight:600; background:#fef3c7; color:#b45309;";
        else if (role === "Administrator" || role === "Admin") roleBadgeStyle = "font-size:10px; padding:2px 6px; border-radius:4px; margin-left:4px; font-weight:600; background:#fdf2f8; color:#be185d;";

        return `
          <tr>
            <td class="primary-cell"><strong>${item.action}</strong></td>
            <td>${item.actor || 'System'} <span style="${roleBadgeStyle}">${role}</span></td>
            <td>${item.target || '-'} <small style="display:block; color:var(--color-text-secondary); font-size:11px;">${item.details || ''}</small></td>
            <td>${item.time || ''}</td>
            <td><span class="status-badge ${catBadge}">${item.category || 'System'}</span></td>
          </tr>
        `;
      }).join("");
    }

    if (categorySelect) categorySelect.addEventListener("change", renderFilteredLogs);
    if (searchInput) searchInput.addEventListener("input", renderFilteredLogs);

    loadAuditLogs();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: USERS
  // --------------------------------------------------------------------------
  if (view === "users") {
    let cachedUsers = [];
    const roleFilter = document.querySelector('select[aria-label="Filter by role"]') || document.querySelector(".card-header select");

    async function loadUsers() {
      body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading users...</td></tr>';
      try {
        cachedUsers = await window.AdminApi.getUsers();
        renderUsers();
      } catch (err) {
        console.error("Failed to load users:", err);
        body.innerHTML = `<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load user accounts.</p><button class="button secondary-button" id="retry-users-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-users-btn")?.addEventListener("click", loadUsers);
      }
    }

    function renderUsers() {
      const selectedRole = roleFilter ? roleFilter.value : "All roles";
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";

      let filtered = cachedUsers;
      if (selectedRole && selectedRole !== "All roles") {
        filtered = filtered.filter(u => (u.role || "").toLowerCase() === selectedRole.toLowerCase());
      }
      if (q) {
        filtered = filtered.filter(u =>
          (u.fullName && u.fullName.toLowerCase().includes(q)) ||
          (u.email && u.email.toLowerCase().includes(q)) ||
          (u.role && u.role.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-text-muted);">No user accounts found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(u => `
        <tr data-user-row="${u.userId}">
          <td class="primary-cell"><strong>${u.fullName}</strong></td>
          <td><span class="status-badge ${u.role === 'Administrator' ? 'danger' : u.role === 'Teacher' ? 'info' : u.role === 'ClassRepresentative' ? 'warning' : 'success'}">${u.role}</span></td>
          <td>${u.email}</td>
          <td><span class="status-badge ${u.isActive ? 'success' : 'danger'}">${u.isActive ? 'Active' : 'Inactive'}</span></td>
          <td>
            <button class="button secondary-button" data-toggle-user="${u.userId}" style="padding:4px 8px; font-size:11px;">
              ${u.isActive ? 'Deactivate' : 'Activate'}
            </button>
          </td>
        </tr>
      `).join("");

      // Bind toggle buttons
      body.querySelectorAll("[data-toggle-user]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const userId = parseInt(btn.dataset.toggleUser, 10);
          const user = cachedUsers.find(u => u.userId === userId);
          const actionText = user && user.isActive ? "deactivate" : "activate";

          btn.disabled = true;
          try {
            const res = await window.AdminApi.toggleUserStatus(userId);
            if (window.UiUtils) window.UiUtils.showToast(res.message || `User account ${actionText}d successfully.`);
            await loadUsers();
          } catch (err) {
            console.error("Toggle user error:", err);
            const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Failed to update user status.";
            if (window.UiUtils) window.UiUtils.showToast(msg, true);
            btn.disabled = false;
          }
        });
      });
    }

    if (roleFilter) roleFilter.addEventListener("change", renderUsers);
    if (searchInput) searchInput.addEventListener("input", renderUsers);

    // Bind "Add user" button
    const addUserBtn = document.querySelector(".page-header .button, .card-header .button");
    if (addUserBtn && addUserBtn.textContent.includes("Add user")) {
      addUserBtn.addEventListener("click", () => {
        openAdminModal({
          title: "Add New User Account",
          subtitle: "Register an authenticated account with assigned role.",
          submitText: "Create Account",
          formHtml: `
            <label>Full Name
              <input type="text" name="fullName" required placeholder="e.g. Dr. John Doe">
            </label>
            <label>Email Address
              <input type="email" name="email" required placeholder="e.g. user@pstu.ac.bd">
            </label>
            <label>Assigned Role
              <select name="role" required>
                <option value="Teacher">Teacher</option>
                <option value="Student" selected>Student</option>
                <option value="ClassRepresentative">Class Representative</option>
              </select>
            </label>
            <label>Initial Password
              <input type="password" name="password" required minlength="8" value="CampusSync2026!#">
            </label>
          `,
          onSubmit: async (form) => {
            const payload = {
              fullName: form.fullName.value.trim(),
              email: form.email.value.trim(),
              role: form.role.value.trim(),
              password: form.password.value
            };
            const res = await window.AdminApi.createUser(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "User created successfully.");
            await loadUsers();
          }
        });
      });
    }

    loadUsers();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: TEACHERS
  // --------------------------------------------------------------------------
  if (view === "teachers") {
    let cachedTeachers = [];

    async function loadTeachers() {
      body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading faculty directory...</td></tr>';
      try {
        cachedTeachers = await window.AdminApi.getTeachers();
        renderTeachers();
      } catch (err) {
        console.error("Failed to load teachers:", err);
        body.innerHTML = `<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load faculty directory.</p><button class="button secondary-button" id="retry-teachers-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-teachers-btn")?.addEventListener("click", loadTeachers);
      }
    }

    function renderTeachers() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedTeachers;
      if (q) {
        filtered = filtered.filter(t =>
          (t.fullName && t.fullName.toLowerCase().includes(q)) ||
          (t.departmentCode && t.departmentCode.toLowerCase().includes(q)) ||
          (t.designation && t.designation.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-text-muted);">No faculty members found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(t => `
        <tr>
          <td class="primary-cell"><strong>${t.fullName}</strong></td>
          <td>${t.departmentCode || '-'} &middot; <span style="color:var(--color-text-secondary); font-size:11px;">${t.designation}</span></td>
          <td>${t.primaryOfferingsCount || 0} active offerings</td>
          <td><span class="status-badge ${t.status === 'Active' ? 'success' : 'danger'}">${t.status}</span></td>
          <td>
            <div class="action-group">
              <button class="button secondary-button" data-edit-teacher="${t.teacherId}" style="padding:4px 8px; font-size:11px;">Edit</button>
              <button class="button secondary-button" data-toggle-teacher="${t.teacherId}" style="padding:4px 8px; font-size:11px;">
                ${t.status === 'Active' ? 'Deactivate' : 'Activate'}
              </button>
            </div>
          </td>
        </tr>
      `).join("");

      body.querySelectorAll("[data-edit-teacher]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const teacherId = parseInt(btn.dataset.editTeacher, 10);
          const teacher = cachedTeachers.find(t => t.teacherId === teacherId);
          if (!teacher) return;

          let depts = [];
          try { depts = await window.AdminApi.getDepartments(); } catch {}
          const deptOptions = depts.map(d => `<option value="${d.departmentId}" ${d.departmentId === teacher.departmentId ? 'selected' : ''}>${d.code} - ${d.name}</option>`).join("");

          openAdminModal({
            title: "Edit Faculty Profile",
            subtitle: `Update academic profile for ${teacher.fullName}.`,
            submitText: "Save Changes",
            formHtml: `
              <label>Full Name
                <input type="text" name="fullName" required value="${teacher.fullName || ''}">
              </label>
              <label>Lecturer Initials
                <input type="text" name="initials" maxlength="10" value="${teacher.lecturerInitials || teacher.initials || ''}">
              </label>
              <label>Department
                <select name="departmentId" required>${deptOptions || `<option value="${teacher.departmentId || 1}">Current Department</option>`}</select>
              </label>
              <label>Designation
                <input type="text" name="designation" required value="${teacher.designation || 'Assistant Professor'}">
              </label>
              <label>Office Room
                <input type="text" name="officeRoom" value="${teacher.officeRoom || ''}">
              </label>
              <label>Status
                <select name="status">
                  <option value="Active" ${teacher.status === 'Active' ? 'selected' : ''}>Active</option>
                  <option value="Inactive" ${teacher.status === 'Inactive' ? 'selected' : ''}>Inactive</option>
                  <option value="On Leave" ${teacher.status === 'On Leave' ? 'selected' : ''}>On Leave</option>
                </select>
              </label>
            `,
            onSubmit: async (form) => {
              const payload = {
                teacherId: teacher.teacherId,
                userId: teacher.userId || 0,
                fullName: form.fullName.value.trim(),
                initials: form.initials.value.trim(),
                departmentId: parseInt(form.departmentId.value, 10),
                designation: form.designation.value.trim(),
                officeRoom: form.officeRoom.value.trim(),
                status: form.status.value,
                isUserActive: form.status.value === "Active"
              };
              const res = await window.AdminApi.updateTeacher(payload);
              if (window.UiUtils) window.UiUtils.showToast(res.message || "Teacher updated successfully.");
              await loadTeachers();
            }
          });
        });
      });

      body.querySelectorAll("[data-toggle-teacher]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const teacherId = parseInt(btn.dataset.toggleTeacher, 10);
          btn.disabled = true;
          try {
            const res = await window.AdminApi.toggleTeacherStatus(teacherId);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Teacher status updated.");
            await loadTeachers();
          } catch (err) {
            console.error("Toggle teacher error:", err);
            const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Failed to update teacher status.";
            if (window.UiUtils) window.UiUtils.showToast(msg, true);
            btn.disabled = false;
          }
        });
      });
    }

    if (searchInput) searchInput.addEventListener("input", renderTeachers);

    // "Add teacher" button
    const addTeacherBtn = document.querySelector('[data-action="add-teacher"]') ||
      Array.from(document.querySelectorAll(".card-header .button, .page-header .button")).find(b => b.textContent.toLowerCase().includes("teacher"));
    if (addTeacherBtn) {
      addTeacherBtn.addEventListener("click", async () => {
        let depts = [];
        try { depts = await window.AdminApi.getDepartments(); } catch {}

        const deptOptions = depts.map(d => `<option value="${d.departmentId}">${d.code} - ${d.name}</option>`).join("");

        openAdminModal({
          title: "Add Faculty Member",
          subtitle: "Register teacher profile and login credentials.",
          submitText: "Register Teacher",
          formHtml: `
            <label>Full Name
              <input type="text" name="fullName" required placeholder="e.g. Dr. A. K. Azad">
            </label>
            <label>Official Email
              <input type="email" name="email" required placeholder="e.g. azad@pstu.ac.bd">
            </label>
            <label>Department
              <select name="departmentId" required>${deptOptions || '<option value="1">CSE</option>'}</select>
            </label>
            <label>Designation
              <input type="text" name="designation" required value="Assistant Professor">
            </label>
            <label>Office Room
              <input type="text" name="officeRoom" placeholder="e.g. Room 402, Academic Bldg">
            </label>
            <label>Initial Password
              <input type="password" name="password" required minlength="8" value="CampusSync2026!#">
            </label>
          `,
          onSubmit: async (form) => {
            const payload = {
              fullName: form.fullName.value.trim(),
              email: form.email.value.trim(),
              departmentId: parseInt(form.departmentId.value, 10),
              designation: form.designation.value.trim(),
              officeRoom: form.officeRoom.value.trim(),
              password: form.password.value
            };
            const res = await window.AdminApi.createTeacher(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Teacher registered successfully.");
            await loadTeachers();
          }
        });
      });
    }

    loadTeachers();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: STUDENTS
  // --------------------------------------------------------------------------
  if (view === "students") {
    let cachedStudents = [];

    async function loadStudents() {
      body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading student directory...</td></tr>';
      try {
        cachedStudents = await window.AdminApi.getStudents();
        renderStudents();
      } catch (err) {
        console.error("Failed to load students:", err);
        body.innerHTML = `<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load students.</p><button class="button secondary-button" id="retry-students-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-students-btn")?.addEventListener("click", loadStudents);
      }
    }

    function renderStudents() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedStudents;
      if (q) {
        filtered = filtered.filter(s =>
          (s.fullName && s.fullName.toLowerCase().includes(q)) ||
          (s.studentIdNumber && s.studentIdNumber.toLowerCase().includes(q)) ||
          (s.sectionName && s.sectionName.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="5" style="text-align:center; padding:24px; color:var(--color-text-muted);">No student records found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(s => `
        <tr>
          <td class="primary-cell"><strong>${s.fullName}</strong></td>
          <td>${s.studentIdNumber}</td>
          <td>${s.batch || 'Batch'} &middot; Section ${s.sectionName || '-'}</td>
          <td><span class="status-badge ${s.status === 'Active' ? 'success' : 'danger'}">${s.status}</span></td>
          <td>
            <div class="action-group">
              <button class="button secondary-button" data-edit-student="${s.studentId}" style="padding:4px 8px; font-size:11px;">Edit</button>
              <button class="button secondary-button" data-toggle-student="${s.studentId}" style="padding:4px 8px; font-size:11px;">
                ${s.status === 'Active' ? 'Deactivate' : 'Activate'}
              </button>
            </div>
          </td>
        </tr>
      `).join("");

      body.querySelectorAll("[data-edit-student]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const studentId = parseInt(btn.dataset.editStudent, 10);
          const student = cachedStudents.find(s => s.studentId === studentId);
          if (!student) return;

          let depts = [], sems = [], secs = [];
          try {
            [depts, sems, secs] = await Promise.all([
              window.AdminApi.getDepartments(),
              window.AdminApi.getSemesters(),
              window.AdminApi.getSections()
            ]);
          } catch {}

          const deptOptions = depts.map(d => `<option value="${d.departmentId}" ${d.departmentId === student.departmentId ? 'selected' : ''}>${d.code} - ${d.name}</option>`).join("");
          const semOptions = sems.map(sm => `<option value="${sm.semesterId}" ${sm.semesterId === student.semesterId ? 'selected' : ''}>${sm.title} (${sm.batch})</option>`).join("");
          const secOptions = secs.map(sc => `<option value="${sc.sectionId}" ${sc.sectionId === student.sectionId ? 'selected' : ''}>${sc.departmentCode} - Sec ${sc.sectionName} (${sc.batch})</option>`).join("");

          openAdminModal({
            title: "Edit Student Record",
            subtitle: `Update enrollment profile for ${student.fullName} (${student.studentIdNumber}).`,
            submitText: "Save Changes",
            formHtml: `
              <label>Full Name
                <input type="text" name="fullName" required value="${student.fullName || ''}">
              </label>
              <label>Student ID Number (Roll)
                <input type="text" name="studentIdNumber" required value="${student.studentIdNumber || ''}">
              </label>
              <label>Department
                <select name="departmentId" required>${deptOptions || `<option value="${student.departmentId || 1}">Current Department</option>`}</select>
              </label>
              <label>Semester
                <select name="semesterId" required>${semOptions || `<option value="${student.semesterId || 1}">Current Semester</option>`}</select>
              </label>
              <label>Section
                <select name="sectionId" required>${secOptions || `<option value="${student.sectionId || 1}">Current Section</option>`}</select>
              </label>
              <label>Enrollment Session
                <input type="text" name="enrollmentSession" value="${student.enrollmentSession || student.session || '2023-24'}">
              </label>
              <label>Status
                <select name="status">
                  <option value="Active" ${student.status === 'Active' ? 'selected' : ''}>Active</option>
                  <option value="Inactive" ${student.status === 'Inactive' ? 'selected' : ''}>Inactive</option>
                  <option value="Graduated" ${student.status === 'Graduated' ? 'selected' : ''}>Graduated</option>
                  <option value="Suspended" ${student.status === 'Suspended' ? 'selected' : ''}>Suspended</option>
                </select>
              </label>
            `,
            onSubmit: async (form) => {
              const payload = {
                studentId: student.studentId,
                userId: student.userId || 0,
                fullName: form.fullName.value.trim(),
                studentIdNumber: form.studentIdNumber.value.trim(),
                departmentId: parseInt(form.departmentId.value, 10),
                semesterId: parseInt(form.semesterId.value, 10),
                sectionId: parseInt(form.sectionId.value, 10),
                enrollmentSession: form.enrollmentSession.value.trim(),
                status: form.status.value,
                isUserActive: form.status.value === "Active"
              };
              const res = await window.AdminApi.updateStudent(payload);
              if (window.UiUtils) window.UiUtils.showToast(res.message || "Student updated successfully.");
              await loadStudents();
            }
          });
        });
      });

      body.querySelectorAll("[data-toggle-student]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const studentId = parseInt(btn.dataset.toggleStudent, 10);
          btn.disabled = true;
          try {
            const res = await window.AdminApi.toggleStudentStatus(studentId);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Student status updated.");
            await loadStudents();
          } catch (err) {
            console.error("Toggle student error:", err);
            const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Failed to update student status.";
            if (window.UiUtils) window.UiUtils.showToast(msg, true);
            btn.disabled = false;
          }
        });
      });
    }

    if (searchInput) searchInput.addEventListener("input", renderStudents);

    // "Add student" button
    const addStudentBtn = document.querySelector('[data-action="add-student"]') ||
      Array.from(document.querySelectorAll(".card-header .button, .page-header .button")).find(b => b.textContent.toLowerCase().includes("student"));
    if (addStudentBtn) {
      addStudentBtn.addEventListener("click", async () => {
        let depts = [], sems = [], secs = [];
        try {
          [depts, sems, secs] = await Promise.all([
            window.AdminApi.getDepartments(),
            window.AdminApi.getSemesters(),
            window.AdminApi.getSections()
          ]);
        } catch {}

        const deptOptions = depts.map(d => `<option value="${d.departmentId}">${d.code} - ${d.name}</option>`).join("");
        const semOptions = sems.map(s => `<option value="${s.semesterId}">${s.title} (${s.batch})</option>`).join("");
        const secOptions = secs.map(sc => `<option value="${sc.sectionId}">${sc.departmentCode} - Sec ${sc.sectionName} (${sc.batch})</option>`).join("");

        openAdminModal({
          title: "Add New Student",
          subtitle: "Register student profile and academic section.",
          submitText: "Register Student",
          formHtml: `
            <label>Full Name
              <input type="text" name="fullName" required placeholder="e.g. Tanvir Ahmed">
            </label>
            <label>Student ID Number (Roll)
              <input type="text" name="studentIdNumber" required placeholder="e.g. 2102045">
            </label>
            <label>Official Email
              <input type="email" name="email" required placeholder="e.g. student@pstu.ac.bd">
            </label>
            <label>Department
              <select name="departmentId" required>${deptOptions || '<option value="1">CSE</option>'}</select>
            </label>
            <label>Semester
              <select name="semesterId" required>${semOptions || '<option value="1">5th Semester</option>'}</select>
            </label>
            <label>Section
              <select name="sectionId" required>${secOptions || '<option value="1">Section A</option>'}</select>
            </label>
            <label>Initial Password
              <input type="password" name="password" required minlength="8" value="CampusSync2026!#">
            </label>
          `,
          onSubmit: async (form) => {
            const payload = {
              fullName: form.fullName.value.trim(),
              studentIdNumber: form.studentIdNumber.value.trim(),
              email: form.email.value.trim(),
              departmentId: parseInt(form.departmentId.value, 10),
              semesterId: parseInt(form.semesterId.value, 10),
              sectionId: parseInt(form.sectionId.value, 10),
              enrollmentSession: "2021-22",
              password: form.password.value
            };
            const res = await window.AdminApi.createStudent(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Student registered successfully.");
            await loadStudents();
          }
        });
      });
    }

    loadStudents();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: COURSES
  // --------------------------------------------------------------------------
  if (view === "courses") {
    let cachedCourses = [];

    async function loadCourses() {
      body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading courses...</td></tr>';
      try {
        cachedCourses = await window.AdminApi.getCourses();
        renderCourses();
      } catch (err) {
        console.error("Failed to load courses:", err);
        body.innerHTML = `<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load courses.</p><button class="button secondary-button" id="retry-courses-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-courses-btn")?.addEventListener("click", loadCourses);
      }
    }

    function renderCourses() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedCourses;
      if (q) {
        filtered = filtered.filter(c =>
          (c.courseCode && c.courseCode.toLowerCase().includes(q)) ||
          (c.courseTitle && c.courseTitle.toLowerCase().includes(q)) ||
          (c.departmentCode && c.departmentCode.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-text-muted);">No courses found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(c => `
        <tr>
          <td class="primary-cell"><strong>${c.courseCode}</strong></td>
          <td>${c.courseTitle}</td>
          <td>${c.departmentCode}</td>
          <td>${c.credits} cr &middot; ${c.courseType} (Sem ${c.semesterNumber})</td>
          <td><span class="status-badge ${c.isActive ? 'success' : 'danger'}">${c.isActive ? 'Active' : 'Inactive'}</span></td>
          <td>
            <button class="button secondary-button" data-toggle-course="${c.courseId}" style="padding:4px 8px; font-size:11px;">
              ${c.isActive ? 'Deactivate' : 'Activate'}
            </button>
          </td>
        </tr>
      `).join("");

      body.querySelectorAll("[data-toggle-course]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const courseId = parseInt(btn.dataset.toggleCourse, 10);
          btn.disabled = true;
          try {
            const res = await window.AdminApi.toggleCourseStatus(courseId);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Course status updated.");
            await loadCourses();
          } catch (err) {
            console.error("Toggle course error:", err);
            const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Failed to update course status.";
            if (window.UiUtils) window.UiUtils.showToast(msg, true);
            btn.disabled = false;
          }
        });
      });
    }

    if (searchInput) searchInput.addEventListener("input", renderCourses);

    // "Create course" button
    const createCourseBtn = document.querySelector(".card-header .button, .page-header .button");
    if (createCourseBtn && createCourseBtn.textContent.includes("course")) {
      createCourseBtn.addEventListener("click", async () => {
        let depts = [];
        try { depts = await window.AdminApi.getDepartments(); } catch {}
        const deptOptions = depts.map(d => `<option value="${d.departmentId}">${d.code} - ${d.name}</option>`).join("");

        openAdminModal({
          title: "Create Academic Course",
          subtitle: "Define new course code, title, and credit units.",
          submitText: "Save Course",
          formHtml: `
            <label>Course Code
              <input type="text" name="courseCode" required placeholder="e.g. CSE-311">
            </label>
            <label>Course Title
              <input type="text" name="courseTitle" required placeholder="e.g. Compiler Design">
            </label>
            <label>Department
              <select name="departmentId" required>${deptOptions || '<option value="1">CSE</option>'}</select>
            </label>
            <label>Credits
              <input type="number" name="credits" step="0.5" min="0.5" max="6.0" value="3.0" required>
            </label>
            <label>Semester Number (1 - 8)
              <input type="number" name="semesterNumber" min="1" max="8" value="5" required>
            </label>
            <label>Course Type
              <select name="courseType" required>
                <option value="Theory" selected>Theory</option>
                <option value="Laboratory">Laboratory</option>
              </select>
            </label>
          `,
          onSubmit: async (form) => {
            const payload = {
              courseCode: form.courseCode.value.trim(),
              courseTitle: form.courseTitle.value.trim(),
              departmentId: parseInt(form.departmentId.value, 10),
              credits: parseFloat(form.credits.value),
              semesterNumber: parseInt(form.semesterNumber.value, 10),
              courseType: form.courseType.value,
              isActive: true
            };
            const res = await window.AdminApi.createCourse(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Course created successfully.");
            await loadCourses();
          }
        });
      });
    }

    loadCourses();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: ROOMS & LABS
  // --------------------------------------------------------------------------
  if (view === "rooms") {
    let cachedRooms = [];

    async function loadRooms() {
      body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading facilities...</td></tr>';
      try {
        cachedRooms = await window.AdminApi.getRooms();
        renderRooms();
      } catch (err) {
        console.error("Failed to load rooms:", err);
        body.innerHTML = `<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load facilities.</p><button class="button secondary-button" id="retry-rooms-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-rooms-btn")?.addEventListener("click", loadRooms);
      }
    }

    function renderRooms() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedRooms;
      if (q) {
        filtered = filtered.filter(r =>
          (r.roomNumber && r.roomNumber.toLowerCase().includes(q)) ||
          (r.building && r.building.toLowerCase().includes(q)) ||
          (r.type && r.type.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-text-muted);">No facilities found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(r => `
        <tr>
          <td class="primary-cell"><strong>${r.roomNumber}</strong></td>
          <td>${r.type}</td>
          <td>${r.building}</td>
          <td>${r.capacity} seats</td>
          <td><span class="status-badge ${r.isAvailable ? 'success' : 'danger'}">${r.isAvailable ? 'Available' : 'Unavailable'}</span></td>
          <td>
            <div class="action-group">
              <button class="button secondary-button" data-edit-room="${r.roomId}" style="padding:4px 8px; font-size:11px;">Edit</button>
              <button class="button secondary-button" data-toggle-room="${r.roomId}" style="padding:4px 8px; font-size:11px;">
                ${r.isAvailable ? 'Deactivate' : 'Activate'}
              </button>
            </div>
          </td>
        </tr>
      `).join("");

      body.querySelectorAll("[data-edit-room]").forEach(btn => {
        btn.addEventListener("click", () => {
          const roomId = parseInt(btn.dataset.editRoom, 10);
          const room = cachedRooms.find(r => r.roomId === roomId);
          if (!room) return;

          openAdminModal({
            title: "Edit Room / Laboratory",
            subtitle: `Update details for ${room.roomNumber} (${room.building}).`,
            submitText: "Save Changes",
            formHtml: `
              <label>Room Number / Name
                <input type="text" name="roomNumber" required value="${room.roomNumber || ''}">
              </label>
              <label>Building
                <input type="text" name="building" required value="${room.building || ''}">
              </label>
              <label>Facility Type
                <select name="type" required>
                  <option value="Classroom" ${room.type === 'Classroom' ? 'selected' : ''}>Classroom</option>
                  <option value="Laboratory" ${room.type === 'Laboratory' ? 'selected' : ''}>Laboratory</option>
                  <option value="Seminar Room" ${room.type === 'Seminar Room' ? 'selected' : ''}>Seminar Room</option>
                </select>
              </label>
              <label>Seating Capacity
                <input type="number" name="capacity" min="1" max="500" value="${room.capacity || 60}" required>
              </label>
              <label>Status
                <select name="isAvailable">
                  <option value="true" ${room.isAvailable ? 'selected' : ''}>Available</option>
                  <option value="false" ${!room.isAvailable ? 'selected' : ''}>Unavailable</option>
                </select>
              </label>
            `,
            onSubmit: async (form) => {
              const payload = {
                roomId: room.roomId,
                roomNumber: form.roomNumber.value.trim(),
                building: form.building.value.trim(),
                type: form.type.value,
                capacity: parseInt(form.capacity.value, 10),
                isAvailable: form.isAvailable.value === "true"
              };
              const res = await window.AdminApi.updateRoom(payload);
              if (window.UiUtils) window.UiUtils.showToast(res.message || "Room updated successfully.");
              await loadRooms();
            }
          });
        });
      });

      body.querySelectorAll("[data-toggle-room]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const roomId = parseInt(btn.dataset.toggleRoom, 10);
          btn.disabled = true;
          try {
            const res = await window.AdminApi.toggleRoomStatus(roomId);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Room status updated.");
            await loadRooms();
          } catch (err) {
            console.error("Toggle room error:", err);
            const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Failed to update room status.";
            if (window.UiUtils) window.UiUtils.showToast(msg, true);
            btn.disabled = false;
          }
        });
      });
    }

    if (searchInput) searchInput.addEventListener("input", renderRooms);

    // "Add room" button
    const addRoomBtn = document.querySelector('[data-action="add-room"]') ||
      Array.from(document.querySelectorAll(".card-header .button, .page-header .button")).find(b => b.textContent.toLowerCase().includes("room"));
    if (addRoomBtn) {
      addRoomBtn.addEventListener("click", () => {
        openAdminModal({
          title: "Register Room / Laboratory",
          subtitle: "Add physical capacity for scheduling and reservations.",
          submitText: "Register Facility",
          formHtml: `
            <label>Room Number / Name
              <input type="text" name="roomNumber" required placeholder="e.g. 301 or Lab-2">
            </label>
            <label>Building
              <input type="text" name="building" required placeholder="e.g. Academic Building 1">
            </label>
            <label>Facility Type
              <select name="type" required>
                <option value="Classroom" selected>Classroom</option>
                <option value="Laboratory">Laboratory</option>
                <option value="Seminar Room">Seminar Room</option>
              </select>
            </label>
            <label>Seating Capacity
              <input type="number" name="capacity" min="1" max="500" value="60" required>
            </label>
          `,
          onSubmit: async (form) => {
            const payload = {
              roomNumber: form.roomNumber.value.trim(),
              building: form.building.value.trim(),
              type: form.type.value,
              capacity: parseInt(form.capacity.value, 10),
              isAvailable: true
            };
            const res = await window.AdminApi.createRoom(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Facility registered successfully.");
            await loadRooms();
          }
        });
      });
    }

    loadRooms();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: SCHEDULES
  // --------------------------------------------------------------------------
  if (view === "schedules") {
    let cachedSchedules = [];

    async function loadSchedules() {
      body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading master schedule...</td></tr>';
      try {
        cachedSchedules = await window.AdminApi.getSchedules();
        renderSchedules();
      } catch (err) {
        console.error("Failed to load schedules:", err);
        body.innerHTML = `<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load schedule data.</p><button class="button secondary-button" id="retry-schedules-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-schedules-btn")?.addEventListener("click", loadSchedules);
      }
    }

    function renderSchedules() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedSchedules;
      if (q) {
        filtered = filtered.filter(s =>
          (s.dayName && s.dayName.toLowerCase().includes(q)) ||
          (s.courseCode && s.courseCode.toLowerCase().includes(q)) ||
          (s.courseTitle && s.courseTitle.toLowerCase().includes(q)) ||
          (s.teacherName && s.teacherName.toLowerCase().includes(q)) ||
          (s.roomNumber && s.roomNumber.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-text-muted);">No published schedules found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(s => `
        <tr>
          <td class="primary-cell"><strong>${s.dayName}</strong></td>
          <td class="schedule-time">${s.startTime} - ${s.endTime}</td>
          <td><strong>${s.courseCode}</strong> &middot; ${s.courseTitle}<span class="course-code">Section ${s.sectionName}</span></td>
          <td>Room ${s.roomNumber} &middot; <span style="font-size:11px; color:var(--color-text-secondary);">${s.teacherName}</span></td>
          <td><span class="status-badge ${s.status === 'Confirmed' ? 'success' : s.status === 'Released' ? 'danger' : 'info'}">${s.status || 'Scheduled'}</span></td>
          <td>
            <button class="button secondary-button" data-edit-schedule="${s.scheduleId}" style="padding:4px 8px; font-size:11px;">Edit</button>
          </td>
        </tr>
      `).join("");

      body.querySelectorAll("[data-edit-schedule]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const scheduleId = parseInt(btn.dataset.editSchedule, 10);
          const schedule = cachedSchedules.find(s => s.scheduleId === scheduleId);
          if (!schedule) return;

          let offerings = [], rooms = [], teachers = [];
          try {
            [offerings, rooms, teachers] = await Promise.all([
              window.AdminApi.getOfferings(),
              window.AdminApi.getRooms(),
              window.AdminApi.getTeachers()
            ]);
          } catch {}

          const offOptions = offerings.map(o => `<option value="${o.offeringId}" ${o.offeringId === schedule.offeringId ? 'selected' : ''}>${o.courseCode} - Sec ${o.sectionName} (Teacher: ${o.primaryTeacherName || 'Assigned'})</option>`).join("");
          const roomOptions = rooms.map(r => `<option value="${r.roomId}" ${r.roomId === schedule.roomId ? 'selected' : ''}>${r.roomNumber} (${r.type}, Cap ${r.capacity})</option>`).join("");
          const teacherOptions = teachers.map(t => `<option value="${t.teacherId}" ${t.teacherId === schedule.teacherId ? 'selected' : ''}>${t.fullName} (${t.departmentCode})</option>`).join("");

          const days = [
            { num: 0, name: "Sunday" },
            { num: 1, name: "Monday" },
            { num: 2, name: "Tuesday" },
            { num: 3, name: "Wednesday" },
            { num: 4, name: "Thursday" },
            { num: 5, name: "Friday" },
            { num: 6, name: "Saturday" }
          ];
          const dayOptions = days.map(d => `<option value="${d.num}" ${d.num === schedule.dayOfWeek ? 'selected' : ''}>${d.name}</option>`).join("");

          const slots = [
            { num: 1, label: "Slot 1 (08:00 - 08:50)" },
            { num: 2, label: "Slot 2 (08:50 - 09:40)" },
            { num: 3, label: "Slot 3 (09:40 - 10:30)" },
            { num: 4, label: "Slot 4 (10:30 - 11:20)" },
            { num: 5, label: "Slot 5 (11:20 - 12:10)" },
            { num: 6, label: "Slot 6 (12:10 - 13:00)" }
          ];
          const slotOptions = slots.map(sl => `<option value="${sl.num}" ${sl.num === schedule.slotNumber ? 'selected' : ''}>${sl.label}</option>`).join("");

          openAdminModal({
            title: "Edit Master Schedule Entry",
            subtitle: "Update routine slot, room, or instructor. Backend verifies conflicts automatically.",
            submitText: "Save Changes",
            formHtml: `
              <label>Course Offering
                <select name="offeringId" required>${offOptions || `<option value="${schedule.offeringId}">Current Offering</option>`}</select>
              </label>
              <label>Assigned Room
                <select name="roomId" required>${roomOptions || `<option value="${schedule.roomId}">Current Room</option>`}</select>
              </label>
              <label>Instructor
                <select name="teacherId" required>${teacherOptions || `<option value="${schedule.teacherId}">Current Teacher</option>`}</select>
              </label>
              <label>Day of Week
                <select name="dayOfWeek" required>${dayOptions}</select>
              </label>
              <label>Slot Number (1 to 6)
                <select name="slotNumber" required>${slotOptions}</select>
              </label>
              <label>Notes (optional)
                <input type="text" name="notes" value="${schedule.notes || ''}" placeholder="e.g. Regular weekly class">
              </label>
            `,
            onSubmit: async (form) => {
              const dayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
              const dayNum = parseInt(form.dayOfWeek.value, 10);
              const payload = {
                scheduleId: schedule.scheduleId,
                offeringId: parseInt(form.offeringId.value, 10),
                roomId: parseInt(form.roomId.value, 10),
                teacherId: parseInt(form.teacherId.value, 10),
                dayOfWeek: dayNum,
                dayName: dayNames[dayNum],
                slotNumber: parseInt(form.slotNumber.value, 10),
                notes: form.notes.value.trim()
              };
              const res = await window.AdminApi.updateSchedule(payload);
              if (window.UiUtils) window.UiUtils.showToast(res.message || "Schedule updated successfully.");
              await loadSchedules();
            }
          });
        });
      });
    }

    if (searchInput) searchInput.addEventListener("input", renderSchedules);

    // "Create schedule" button
    const createScheduleBtn = document.querySelector('[data-action="create-schedule"]') ||
      Array.from(document.querySelectorAll(".card-header .button, .page-header .button")).find(b => b.textContent.toLowerCase().includes("schedule"));
    if (createScheduleBtn) {
      createScheduleBtn.addEventListener("click", async () => {
        let offerings = [], rooms = [], teachers = [];
        try {
          [offerings, rooms, teachers] = await Promise.all([
            window.AdminApi.getOfferings(),
            window.AdminApi.getRooms(),
            window.AdminApi.getTeachers()
          ]);
        } catch {}

        const offOptions = offerings.map(o => `<option value="${o.offeringId}">${o.courseCode} - Sec ${o.sectionName} (Teacher: ${o.primaryTeacherName || 'Assigned'})</option>`).join("");
        const roomOptions = rooms.map(r => `<option value="${r.roomId}">${r.roomNumber} (${r.type}, Cap ${r.capacity})</option>`).join("");
        const teacherOptions = teachers.map(t => `<option value="${t.teacherId}">${t.fullName} (${t.departmentCode})</option>`).join("");

        openAdminModal({
          title: "Create Master Schedule Entry",
          subtitle: "Assign class routine slot. Backend automatically verifies teacher and room conflicts.",
          submitText: "Save Schedule",
          formHtml: `
            <label>Course Offering
              <select name="offeringId" required>${offOptions || '<option value="1">Course Offering 1</option>'}</select>
            </label>
            <label>Assigned Room
              <select name="roomId" required>${roomOptions || '<option value="1">Room 301</option>'}</select>
            </label>
            <label>Instructor
              <select name="teacherId" required>${teacherOptions || '<option value="1">Teacher</option>'}</select>
            </label>
            <label>Day of Week
              <select name="dayOfWeek" required>
                <option value="0">Sunday</option>
                <option value="1" selected>Monday</option>
                <option value="2">Tuesday</option>
                <option value="3">Wednesday</option>
                <option value="4">Thursday</option>
                <option value="5">Friday</option>
                <option value="6">Saturday</option>
              </select>
            </label>
            <label>Slot Number (1 to 6)
              <select name="slotNumber" required>
                <option value="1" selected>Slot 1 (08:00 - 08:50)</option>
                <option value="2">Slot 2 (08:50 - 09:40)</option>
                <option value="3">Slot 3 (09:40 - 10:30)</option>
                <option value="4">Slot 4 (10:30 - 11:20)</option>
                <option value="5">Slot 5 (11:20 - 12:10)</option>
                <option value="6">Slot 6 (12:10 - 13:00)</option>
              </select>
            </label>
            <label>Notes (optional)
              <input type="text" name="notes" placeholder="e.g. Regular weekly class">
            </label>
          `,
          onSubmit: async (form) => {
            const dayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
            const dayNum = parseInt(form.dayOfWeek.value, 10);
            const payload = {
              offeringId: parseInt(form.offeringId.value, 10),
              roomId: parseInt(form.roomId.value, 10),
              teacherId: parseInt(form.teacherId.value, 10),
              dayOfWeek: dayNum,
              dayName: dayNames[dayNum],
              slotNumber: parseInt(form.slotNumber.value, 10),
              notes: form.notes.value.trim()
            };
            const res = await window.AdminApi.createSchedule(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Schedule created successfully.");
            await loadSchedules();
          }
        });
      });
    }

    loadSchedules();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: RESERVATIONS
  // --------------------------------------------------------------------------
  if (view === "reservations") {
    let cachedReservations = [];

    async function loadReservations() {
      body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading reservations...</td></tr>';
      try {
        cachedReservations = await window.AdminApi.getReservations();
        renderReservations();
      } catch (err) {
        console.error("Failed to load reservations:", err);
        body.innerHTML = `<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load reservations.</p><button class="button secondary-button" id="retry-reservations-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-reservations-btn")?.addEventListener("click", loadReservations);
      }
    }

    function renderReservations() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedReservations;
      if (q) {
        filtered = filtered.filter(r =>
          (r.classDate && r.classDate.toLowerCase().includes(q)) ||
          (r.roomNumber && r.roomNumber.toLowerCase().includes(q)) ||
          (r.courseCode && r.courseCode.toLowerCase().includes(q)) ||
          (r.teacherName && r.teacherName.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-text-muted);">No reservation records found.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(r => `
        <tr>
          <td class="primary-cell"><strong>${r.classDate}</strong></td>
          <td class="schedule-time">${r.startTime} - ${r.endTime}</td>
          <td>Room ${r.roomNumber}</td>
          <td><strong>${r.courseCode || 'Slot'}</strong> &middot; ${r.teacherName}</td>
          <td><span class="status-badge ${r.reservationStatus === 'Reserved' ? 'success' : 'danger'}">${r.reservationStatus}</span></td>
          <td><small style="color:var(--color-text-secondary);">${r.purpose || 'Make-up class'}</small></td>
        </tr>
      `).join("");
    }

    if (searchInput) searchInput.addEventListener("input", renderReservations);

    loadReservations();
    return;
  }

  // --------------------------------------------------------------------------
  // VIEW: NOTICES
  // --------------------------------------------------------------------------
  if (view === "notices") {
    let cachedNotices = [];

    function escapeHtml(text) {
      if (!text) return '';
      return String(text)
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#039;");
    }

    async function loadNotices() {
      body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:32px; color:var(--color-text-secondary);"><div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div> Loading notice register...</td></tr>';
      try {
        cachedNotices = await window.AdminApi.getNotices();
        renderNotices();
      } catch (err) {
        console.error("Failed to load notices:", err);
        body.innerHTML = `<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-danger);"><p style="margin:0 0 8px 0; font-weight:600;">Unable to load notices.</p><button class="button secondary-button" id="retry-notices-btn" style="font-size:11px;">Retry</button></td></tr>`;
        document.getElementById("retry-notices-btn")?.addEventListener("click", loadNotices);
      }
    }

    function renderNotices() {
      const q = searchInput ? searchInput.value.trim().toLowerCase() : "";
      let filtered = cachedNotices;
      if (q) {
        filtered = filtered.filter(n =>
          (n.title && n.title.toLowerCase().includes(q)) ||
          (n.content && n.content.toLowerCase().includes(q)) ||
          (n.body && n.body.toLowerCase().includes(q)) ||
          (n.authorName && n.authorName.toLowerCase().includes(q)) ||
          (n.targetDepartmentName && n.targetDepartmentName.toLowerCase().includes(q)) ||
          (n.targetDepartmentCode && n.targetDepartmentCode.toLowerCase().includes(q)) ||
          (n.targetSectionName && n.targetSectionName.toLowerCase().includes(q)) ||
          (n.targetSemesterBatch && n.targetSemesterBatch.toLowerCase().includes(q))
        );
      }

      if (!filtered.length) {
        body.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:24px; color:var(--color-text-muted);">No notices recorded in register.</td></tr>';
        return;
      }

      body.innerHTML = filtered.map(n => {
        const title = escapeHtml(n.title || "Untitled Notice");
        const bodyPreview = escapeHtml(n.content || n.body || "");
        const author = escapeHtml(n.authorName || "Administrator");
        const scope = escapeHtml(n.scope || n.audienceScope || "All");
        const dateStr = escapeHtml(n.createdAtFormatted || (n.createdAt ? new Date(n.createdAt).toLocaleDateString() : ""));

        let targetText = "Campus Wide";
        if (scope === "Department") {
          targetText = n.targetDepartmentCode ? `Dept: ${escapeHtml(n.targetDepartmentCode)}` : (n.targetDepartmentName ? `Dept: ${escapeHtml(n.targetDepartmentName)}` : "Department");
        } else if (scope === "Semester") {
          targetText = n.targetSemesterBatch ? `Semester: ${escapeHtml(n.targetSemesterBatch)}` : (n.targetSemesterId ? `Semester #${n.targetSemesterId}` : "Semester");
        } else if (scope === "Section") {
          targetText = n.targetSectionName ? `Section: ${escapeHtml(n.targetSectionName)}` : (n.targetSectionId ? `Section #${n.targetSectionId}` : "Section");
        }

        return `
          <tr>
            <td class="primary-cell">
              <strong>${title}</strong>
              ${bodyPreview ? `<small style="display:block; color:var(--color-text-muted); font-size:11px; max-width:280px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap;">${bodyPreview}</small>` : ''}
            </td>
            <td><strong>${scope}</strong> &middot; <small class="text-muted">${targetText}</small></td>
            <td>${author}</td>
            <td>${dateStr}</td>
            <td><span class="status-badge ${n.isActive ? 'success' : 'warning'}">${n.isActive ? 'Active' : 'Archived'}</span></td>
            <td>
              ${n.isActive ? `
                <button class="button secondary-button" data-deactivate-notice="${n.noticeId}" style="padding:4px 8px; font-size:11px;">
                  Archive
                </button>
              ` : '<span style="font-size:11px; color:var(--color-text-muted);">&mdash;</span>'}
            </td>
          </tr>
        `;
      }).join("");

      body.querySelectorAll("[data-deactivate-notice]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const noticeId = parseInt(btn.dataset.deactivateNotice, 10);
          if (!confirm("Are you sure you want to archive this notice? It will no longer appear in active feeds.")) {
            return;
          }
          btn.disabled = true;
          try {
            const res = await window.AdminApi.deactivateNotice(noticeId);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Notice archived.");
            await loadNotices();
          } catch (err) {
            console.error("Deactivate notice error:", err);
            const msg = (err.data && (err.data.message || err.data.error)) || err.message || "Failed to archive notice.";
            if (window.UiUtils) window.UiUtils.showToast(msg, true);
            btn.disabled = false;
          }
        });
      });
    }

    if (searchInput) searchInput.addEventListener("input", renderNotices);

    // "Create notice" button
    const createNoticeBtn = document.querySelector(".card-header .button, .page-header .button");
    if (createNoticeBtn && createNoticeBtn.textContent.includes("notice")) {
      createNoticeBtn.addEventListener("click", () => {
        openAdminModal({
          title: "Publish Department Notice",
          subtitle: "Broadcast announcements to campus members, departments, semesters, or sections.",
          submitText: "Publish Notice",
          formHtml: `
            <label>Notice Title
              <input type="text" name="title" required placeholder="e.g. Schedule Update for Fall Semester" minlength="3" maxlength="150">
            </label>
            <label>Audience Scope
              <select name="audienceScope" id="admin-notice-scope" required>
                <option value="All" selected>All (Campus-wide)</option>
                <option value="Department">Department</option>
                <option value="Semester">Semester</option>
                <option value="Section">Section</option>
              </select>
            </label>
            <div id="target-department-group" style="display:none;">
              <label>Target Department
                <select name="departmentId" id="admin-notice-dept">
                  <option value="">Loading departments...</option>
                </select>
              </label>
            </div>
            <div id="target-semester-group" style="display:none;">
              <label>Target Semester
                <select name="semesterId" id="admin-notice-sem">
                  <option value="">Loading semesters...</option>
                </select>
              </label>
            </div>
            <div id="target-section-group" style="display:none;">
              <label>Target Section
                <select name="sectionId" id="admin-notice-sec">
                  <option value="">Loading sections...</option>
                </select>
              </label>
            </div>
            <label>Notice Body
              <textarea name="body" rows="4" required placeholder="Enter announcement text..."></textarea>
            </label>
          `,
          onOpen: async (dialog, form) => {
            const scopeSelect = form.querySelector("#admin-notice-scope");
            const deptGroup = form.querySelector("#target-department-group");
            const semGroup = form.querySelector("#target-semester-group");
            const secGroup = form.querySelector("#target-section-group");
            const deptSelect = form.querySelector("#admin-notice-dept");
            const semSelect = form.querySelector("#admin-notice-sem");
            const secSelect = form.querySelector("#admin-notice-sec");

            let departmentsLoaded = false;
            let semestersLoaded = false;
            let sectionsLoaded = false;

            async function updateTargetVisibility() {
              const scope = scopeSelect.value;
              deptGroup.style.display = scope === "Department" ? "block" : "none";
              semGroup.style.display = scope === "Semester" ? "block" : "none";
              secGroup.style.display = scope === "Section" ? "block" : "none";

              if (scope === "Department" && !departmentsLoaded) {
                try {
                  const depts = await window.AdminApi.getDepartments();
                  const list = Array.isArray(depts) ? depts : (depts && depts.data ? depts.data : []);
                  deptSelect.innerHTML = '<option value="">-- Select Department --</option>' + list.map(d =>
                    `<option value="${d.departmentId}">${escapeHtml(d.name)} (${escapeHtml(d.code)})</option>`
                  ).join('');
                  departmentsLoaded = true;
                } catch (e) {
                  deptSelect.innerHTML = '<option value="">Failed to load departments</option>';
                }
              }

              if (scope === "Semester" && !semestersLoaded) {
                try {
                  const sems = await window.AdminApi.getSemesters();
                  const list = Array.isArray(sems) ? sems : (sems && sems.data ? sems.data : []);
                  semSelect.innerHTML = '<option value="">-- Select Semester --</option>' + list.map(s =>
                    `<option value="${s.semesterId}">${escapeHtml(s.name || s.batch || `Semester ${s.semesterNumber}`)}</option>`
                  ).join('');
                  semestersLoaded = true;
                } catch (e) {
                  semSelect.innerHTML = '<option value="">Failed to load semesters</option>';
                }
              }

              if (scope === "Section" && !sectionsLoaded) {
                try {
                  const secs = await window.AdminApi.getSections();
                  const list = Array.isArray(secs) ? secs : (secs && secs.data ? secs.data : []);
                  secSelect.innerHTML = '<option value="">-- Select Section --</option>' + list.map(s =>
                    `<option value="${s.sectionId}">${escapeHtml(s.sectionName || `Section ${s.sectionId}`)}${s.departmentCode ? ` (${escapeHtml(s.departmentCode)})` : ''}</option>`
                  ).join('');
                  sectionsLoaded = true;
                } catch (e) {
                  secSelect.innerHTML = '<option value="">Failed to load sections</option>';
                }
              }
            }

            scopeSelect.addEventListener("change", () => {
              // Reset other selectors when scope changes
              deptSelect.value = "";
              semSelect.value = "";
              secSelect.value = "";
              updateTargetVisibility();
            });

            await updateTargetVisibility();
          },
          onSubmit: async (form) => {
            const title = form.title.value.trim();
            const bodyText = form.body.value.trim();
            const audienceScope = form.audienceScope.value;

            if (!title) throw new Error("Notice title is required.");
            if (!bodyText) throw new Error("Notice body content is required.");

            const payload = {
              title: title,
              body: bodyText,
              audienceScope: audienceScope
            };

            if (audienceScope === "Department") {
              const deptVal = form.departmentId ? form.departmentId.value : "";
              if (!deptVal) throw new Error("Please select a target Department.");
              payload.departmentId = parseInt(deptVal, 10);
            } else if (audienceScope === "Semester") {
              const semVal = form.semesterId ? form.semesterId.value : "";
              if (!semVal) throw new Error("Please select a target Semester.");
              payload.semesterId = parseInt(semVal, 10);
            } else if (audienceScope === "Section") {
              const secVal = form.sectionId ? form.sectionId.value : "";
              if (!secVal) throw new Error("Please select a target Section.");
              payload.sectionId = parseInt(secVal, 10);
            }

            const res = await window.AdminApi.createNotice(payload);
            if (window.UiUtils) window.UiUtils.showToast(res.message || "Notice published successfully.");
            await loadNotices();
          }
        });
      });
    }

    loadNotices();
    return;
  }
});

// ----------------------------------------------------------------------------
// Reusable Admin Shell, Popover, and Icons Helpers
// ----------------------------------------------------------------------------
function ensureAdminNotificationPopover() {
  if (typeof window.ensureNotificationPopover === "function") {
    window.ensureNotificationPopover();
  }
}

function refreshAdminStyles() {
  document.querySelectorAll('link[rel="stylesheet"]').forEach((stylesheet) => {
    if (!stylesheet.href.startsWith(window.location.origin)) return;
    const url = new URL(stylesheet.href);
    url.searchParams.set("v", "campus-sync-ui-20261002-5");
    stylesheet.href = url.toString();
  });
}

function ensureAdminShell() {
  if (document.querySelector(".topbar")) return;
  const links = [
    ["dashboard.html", "bi bi-speedometer2", "Overview"],
    ["users.html", "bi bi-people", "Users"],
    ["teachers.html", "bi bi-person-workspace", "Teachers"],
    ["students.html", "bi bi-mortarboard", "Students"],
    ["courses.html", "bi bi-journal-text", "Courses"],
    ["rooms.html", "bi bi-building", "Rooms & labs"],
    ["schedules.html", "bi bi-calendar3", "Schedules"],
    ["reservations.html", "bi bi-calendar-check", "Reservations"],
    ["notices.html", "bi bi-megaphone", "Notices"],
    ["audit-log.html", "bi bi-clock-history", "Audit log"]
  ];
  const nav = links.map(([href, icon, label]) => `<a class="sidebar-link${window.location.pathname.endsWith(href) ? " active" : ""}" href="${href}"><i class="${icon}" aria-hidden="true"></i><span>${label}</span></a>`).join("");
  const header = document.createElement("header");
  header.className = "topbar";
  header.innerHTML = `<div class="topbar-inner"><a class="brand" href="dashboard.html"><span class="brand-mark">CS</span><span class="brand-name">Campus <span>Sync</span></span></a><nav class="top-nav" aria-label="Primary navigation">${nav}</nav><div class="topbar-actions"><button class="icon-button" aria-label="Notifications">&#128276;<span class="notification-count" data-notification-count style="display:none;"></span></button><div class="profile-menu"><span class="profile-avatar" data-user-avatar>SK</span><span class="profile-info"><strong class="profile-name" data-user-name>Administrator</strong><span class="profile-role" data-user-role>Administrator</span></span><button class="logout-button" type="button" data-logout>Log out</button></div></div></div>`;
  document.body.prepend(header);

  ensureAdminNotificationPopover();

  const nameEl = header.querySelector("[data-user-name]");
  const roleEl = header.querySelector("[data-user-role]");
  const avatarEl = header.querySelector("[data-user-avatar]");

  if (window.Auth) {
    window.Auth.getCurrentUser().then((authUser) => {
      if (authUser && authUser.isAuthenticated) {
        if (nameEl) nameEl.textContent = authUser.fullName || authUser.email;
        if (roleEl) roleEl.textContent = authUser.role;
        if (avatarEl) avatarEl.textContent = authUser.initials || "CS";
      }
    }).catch(() => {});
  }

  const logoutBtn = header.querySelector("[data-logout]");
  if (logoutBtn) {
    logoutBtn.addEventListener("click", async () => {
      if (window.Auth) {
        await window.Auth.logout();
      } else {
        try { window.sessionStorage.clear(); } catch (e) { window.sessionStorage.removeItem("campusSyncUser"); }
        window.location.href = "../login.html";
      }
    });
  }
}

function loadAdminIcons() {
  if (document.querySelector("[data-bootstrap-icons]")) return;
  const icons = document.createElement("link");
  icons.rel = "stylesheet";
  icons.href = "https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css";
  icons.setAttribute("data-bootstrap-icons", "true");
  document.head.appendChild(icons);
}
