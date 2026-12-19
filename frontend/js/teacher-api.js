// ============================================================================
// Campus Sync - Teacher API Client
// Standardized API wrapper for all Teacher workflows:
// Dashboard, Next Teaching Day, Confirmations, Cutoff Deadline,
// Released Slot Inventory, First-Come-First-Served Reservations,
// Weekly Schedule Routine, Course Workspace, Resources, Assignments,
// Submissions, Notices, Notifications, and Profile Settings.
// ============================================================================

(function (window) {
  "use strict";

  const TeacherApi = {
    // ------------------------------------------------------------------------
    // 1. Dashboard & Core Overview
    // ------------------------------------------------------------------------
    async getDashboard() {
      const res = await window.ApiClient.get("/Teacher/DashboardData");
      return res && res.data ? res.data : res;
    },

    // ------------------------------------------------------------------------
    // 2. Schedule Confirmations & Dynamic Cutoff (BR-01, BR-02)
    // ------------------------------------------------------------------------
    async getNextTeachingDay(date) {
      const endpoint = "/Schedule/NextTeachingDay" + (date ? `?date=${encodeURIComponent(date)}` : "");
      return await window.ApiClient.get(endpoint);
    },

    async getDeadlineStatus(date) {
      const endpoint = "/Schedule/DeadlineStatus" + (date ? `?date=${encodeURIComponent(date)}` : "");
      return await window.ApiClient.get(endpoint);
    },

    async confirmClass(scheduleId, classDate, remarks) {
      return await window.ApiClient.post("/Schedule/Confirm", {
        scheduleId: Number(scheduleId),
        classDate: classDate || null,
        remarks: remarks || null
      });
    },

    async declineClass(scheduleId, classDate, remarks) {
      return await window.ApiClient.post("/Schedule/Decline", {
        scheduleId: Number(scheduleId),
        classDate: classDate || null,
        remarks: remarks || null
      });
    },

    // ------------------------------------------------------------------------
    // 3. Released Slot Inventory & FCFS Reservations (BR-03, BR-04, BR-05, BR-06)
    // ------------------------------------------------------------------------
    async getReleasedSlots(date) {
      const endpoint = "/Reservation/AvailableSlots" + (date ? `?date=${encodeURIComponent(date)}` : "");
      return await window.ApiClient.get(endpoint);
    },

    async checkConflicts(roomId, classDate, startTime, endTime, excludeScheduleId, excludeReservationId) {
      return await window.ApiClient.post("/Reservation/CheckConflicts", {
        roomId: roomId ? Number(roomId) : null,
        classDate: classDate,
        startTime: startTime,
        endTime: endTime,
        excludeScheduleId: excludeScheduleId ? Number(excludeScheduleId) : null,
        excludeReservationId: excludeReservationId ? Number(excludeReservationId) : null
      });
    },

    async createReservation(originalScheduleId, classDate, targetOfferingId, purpose, customRoomId) {
      return await window.ApiClient.post("/Reservation/Reserve", {
        originalScheduleId: Number(originalScheduleId),
        classDate: classDate,
        targetOfferingId: Number(targetOfferingId),
        purpose: purpose || "Makeup/Extra session",
        customRoomId: customRoomId ? Number(customRoomId) : null
      });
    },

    async getMyReservations() {
      return await window.ApiClient.get("/Reservation/MyReservations");
    },

    async cancelReservation(reservationId) {
      return await window.ApiClient.postForm("/Reservation/Cancel", {
        reservationId: Number(reservationId)
      });
    },

    // ------------------------------------------------------------------------
    // 4. Master Weekly Schedule Routine
    // ------------------------------------------------------------------------
    async getMySchedule(day) {
      const endpoint = "/Teacher/MySchedule" + (day && day !== "all" ? `?day=${encodeURIComponent(day)}` : "");
      return await window.ApiClient.get(endpoint);
    },

    // ------------------------------------------------------------------------
    // 5. Course Workspace (BR-12, Phase 3E)
    // ------------------------------------------------------------------------
    async getMyCourses() {
      return await window.ApiClient.get("/Course/MyCourses");
    },

    async getCourseWorkspace(offeringId) {
      return await window.ApiClient.get(`/Course/Workspace?offeringId=${encodeURIComponent(offeringId)}`);
    },

    async getCourseDetails(courseId) {
      return await window.ApiClient.get(`/Course/Details?id=${encodeURIComponent(courseId)}`);
    },

    // ------------------------------------------------------------------------
    // 6. Course Resources (BR-12)
    // ------------------------------------------------------------------------
    async getCourseResources(offeringId) {
      return await window.ApiClient.get(`/Resource/CourseResources?offeringId=${encodeURIComponent(offeringId)}`);
    },

    async createResource(offeringIdOrFormData, title, description, fileType, storagePath, fileSize, file) {
      if (offeringIdOrFormData instanceof FormData) {
        return await window.ApiClient.upload("/Resource/Create", offeringIdOrFormData);
      }

      if (file instanceof File || file instanceof Blob) {
        const formData = new FormData();
        formData.append("offeringId", offeringIdOrFormData);
        formData.append("title", title);
        if (description) formData.append("description", description);
        if (fileType) formData.append("fileType", fileType);
        formData.append("file", file);
        return await window.ApiClient.upload("/Resource/Create", formData);
      }

      return await window.ApiClient.post("/Resource/Create", {
        offeringId: Number(offeringIdOrFormData),
        title: title,
        description: description || null,
        fileType: fileType || "PDF",
        fileSize: fileSize || "1.5 MB",
        storagePath: storagePath || `/uploads/resources/${offeringIdOrFormData}/${encodeURIComponent(title)}.pdf`
      });
    },

    async uploadResource(formData) {
      return await window.ApiClient.upload("/Resource/Create", formData);
    },

    getResourceDownloadUrl(resourceId) {
      return window.ApiClient.resolveUrl(`/Resource/Download?id=${encodeURIComponent(resourceId)}`);
    },

    async deleteResource(id) {
      return await window.ApiClient.postForm("/Resource/Delete", {
        id: Number(id)
      });
    },

    // ------------------------------------------------------------------------
    // 7. Course Assignments & Submissions (BR-11)
    // ------------------------------------------------------------------------
    async getCourseAssignments(offeringId) {
      return await window.ApiClient.get(`/Assignment/CourseAssignments?offeringId=${encodeURIComponent(offeringId)}`);
    },

    async createAssignment(offeringId, title, description, deadline, maxMarks) {
      return await window.ApiClient.post("/Assignment/Create", {
        offeringId: Number(offeringId),
        title: title,
        description: description || null,
        deadline: deadline,
        maxMarks: Number(maxMarks) || 20.0
      });
    },

    async getAssignmentSubmissions(assignmentId) {
      return await window.ApiClient.get(`/AssignmentSubmission/AllSubmissions?assignmentId=${encodeURIComponent(assignmentId)}`);
    },

    async getEligibleExtensionStudents(assignmentId) {
      return await window.ApiClient.get(`/Assignment/EligibleExtensionStudents?assignmentId=${encodeURIComponent(assignmentId)}`);
    },

    async grantExtension(assignmentId, studentId, extendedDeadline, reason) {
      return await window.ApiClient.post("/Assignment/GrantExtension", {
        assignmentId: Number(assignmentId),
        studentId: Number(studentId),
        extendedDeadline: extendedDeadline,
        reason: reason || "Faculty approved extension"
      });
    },

    async gradeSubmission(submissionId, marksAwarded, feedback) {
      return await window.ApiClient.post("/AssignmentSubmission/Grade", {
        submissionId: Number(submissionId),
        marksAwarded: Number(marksAwarded),
        feedback: feedback || null
      });
    },

    // ------------------------------------------------------------------------
    // 8. Notices & Announcements (BR-08)
    // ------------------------------------------------------------------------
    async getVisibleNotices(scope) {
      const endpoint = "/Notice/VisibleNotices" + (scope ? `?scope=${encodeURIComponent(scope)}` : "");
      return await window.ApiClient.get(endpoint);
    },

    async createNotice(title, body, audienceScope, departmentId, offeringId, sectionId) {
      return await window.ApiClient.post("/Notice/Create", {
        title: title,
        body: body,
        audienceScope: audienceScope || "Section",
        departmentId: departmentId ? Number(departmentId) : null,
        offeringId: offeringId ? Number(offeringId) : null,
        sectionId: sectionId ? Number(sectionId) : null
      });
    },

    async deactivateNotice(id) {
      return await window.ApiClient.postForm("/Notice/Deactivate", {
        id: Number(id)
      });
    },

    // ------------------------------------------------------------------------
    // 9. Notifications (BR-10)
    // ------------------------------------------------------------------------
    async getNotifications(limit = 50) {
      return await window.ApiClient.get(`/Notification/List?limit=${encodeURIComponent(limit)}`);
    },

    async getUnreadCount() {
      const res = await window.ApiClient.get("/Notification/UnreadCount");
      return res && typeof res.unreadCount === "number" ? res.unreadCount : 0;
    },

    async markNotificationRead(notificationId) {
      return await window.ApiClient.postForm("/Notification/MarkAsRead", {
        notificationId: Number(notificationId)
      });
    },

    async markAllNotificationsRead() {
      return await window.ApiClient.post("/Notification/MarkAllAsRead", {});
    },

    // ------------------------------------------------------------------------
    // 10. Teacher Profile & Settings
    // ------------------------------------------------------------------------
    async getProfile() {
      const res = await window.ApiClient.get("/Teacher/ProfileData");
      return res && res.data ? res.data : res;
    },

    async updateProfile(phoneNumber, roomNumber) {
      return await window.ApiClient.post("/Teacher/UpdateProfile", {
        phoneNumber: phoneNumber || null,
        roomNumber: roomNumber || null
      });
    },

    // ------------------------------------------------------------------------
    // 11. Course Discussions & Moderation
    // ------------------------------------------------------------------------
    async getDiscussions(offeringId) {
      return await window.ApiClient.get(`/Discussion/OfferingDiscussions?offeringId=${encodeURIComponent(offeringId)}`);
    },

    async createDiscussionThread(offeringId, title, content) {
      return await window.ApiClient.post("/Discussion/CreateThread", {
        offeringId: Number(offeringId),
        title,
        content
      });
    },

    async createDiscussionReply(offeringId, parentDiscussionId, content) {
      return await window.ApiClient.post("/Discussion/CreateReply", {
        offeringId: Number(offeringId),
        parentDiscussionId: Number(parentDiscussionId),
        content
      });
    },

    async hideDiscussion(discussionId, reason) {
      return await window.ApiClient.post("/Discussion/Hide", {
        discussionId: Number(discussionId),
        reason: reason || null
      });
    },

    async restoreDiscussion(discussionId) {
      return await window.ApiClient.post("/Discussion/Restore", {
        discussionId: Number(discussionId)
      });
    }
  };

  window.TeacherApi = TeacherApi;
})(window);
