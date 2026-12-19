/**
 * Campus Sync - Student API Client Module
 * Provides unified, authenticated access to the real ASP.NET Core backend for Student operations.
 */
(function (window) {
  "use strict";

  const StudentApi = {
    /**
     * Retrieves student dashboard metrics and schedules.
     */
    async getDashboard() {
      return window.ApiClient.get("/Student/DashboardData");
    },

    /**
     * Retrieves the student's section timetable.
     * @param {string} [day] - Optional day filter (e.g. 'Sunday')
     */
    async getTimetable(day) {
      const q = day && day !== "all" ? `?day=${encodeURIComponent(day)}` : "";
      return window.ApiClient.get(`/Student/Timetable${q}`);
    },

    /**
     * Retrieves enrolled course offerings for the authenticated student.
     */
    async getMyCourses() {
      return window.ApiClient.get("/Course/MyCourses");
    },

    /**
     * Retrieves full course workspace including resources, notices, and assignments.
     * @param {number} offeringId
     */
    async getCourseWorkspace(offeringId) {
      return window.ApiClient.get(`/Course/Workspace?offeringId=${encodeURIComponent(offeringId)}`);
    },

    /**
     * Retrieves learning resources for a course offering.
     * @param {number} offeringId
     */
    async getResources(offeringId) {
      return window.ApiClient.get(`/Resource/CourseResources?offeringId=${encodeURIComponent(offeringId)}`);
    },

    /**
     * Resolves the download URL for a resource.
     * @param {number} resourceId
     */
    getResourceDownloadUrl(resourceId) {
      return window.ApiClient.resolveUrl(`/Resource/Download?id=${encodeURIComponent(resourceId)}`);
    },

    /**
     * Retrieves assignments for a course offering.
     * @param {number} offeringId
     */
    async getAssignments(offeringId) {
      return window.ApiClient.get(`/Assignment/CourseAssignments?offeringId=${encodeURIComponent(offeringId)}`);
    },

    /**
     * Retrieves the student's submission for a given assignment.
     * @param {number} assignmentId
     */
    async getMySubmission(assignmentId) {
      return window.ApiClient.get(`/AssignmentSubmission/MySubmission?assignmentId=${encodeURIComponent(assignmentId)}`);
    },

    /**
     * Submits an assignment solution with optional multipart file upload (BR-11).
     * @param {Object|FormData} payload - FormData or { assignmentId, contentNotes, file }
     */
    async submitAssignment(payload) {
      if (payload instanceof FormData) {
        return window.ApiClient.upload("/AssignmentSubmission/Submit", payload);
      }

      const formData = new FormData();
      formData.append("assignmentId", String(Number(payload.assignmentId)));
      const notes = payload.contentNotes !== undefined ? payload.contentNotes : (payload.submissionText || "");
      if (notes) {
        formData.append("contentNotes", notes);
      }
      if (payload.file instanceof File) {
        formData.append("file", payload.file);
      }
      return window.ApiClient.upload("/AssignmentSubmission/Submit", formData);
    },

    /**
     * Retrieves notices scoped to the student's academic profile.
     * @param {string} [scope] - Optional scope filter ('All', 'Department', 'Semester', 'Section')
     */
    async getNotices(scope) {
      const q = scope && scope !== "all" ? `?scope=${encodeURIComponent(scope)}` : "";
      return window.ApiClient.get(`/Notice/VisibleNotices${q}`);
    },

    /**
     * Retrieves details of a specific notice.
     * @param {number} id
     */
    async getNoticeDetails(id) {
      return window.ApiClient.get(`/Notice/Details?id=${encodeURIComponent(id)}`);
    },

    /**
     * Retrieves user notifications feed.
     * @param {number} [limit=50]
     */
    async getNotifications(limit = 50) {
      return window.ApiClient.get(`/Notification/List?limit=${encodeURIComponent(limit)}`);
    },

    /**
     * Marks a single notification as read.
     * @param {number} notificationId
     */
    async markNotificationRead(notificationId) {
      return window.ApiClient.post(`/Notification/MarkAsRead?notificationId=${encodeURIComponent(notificationId)}`);
    },

    /**
     * Marks all notifications for the user as read.
     */
    async markAllNotificationsRead() {
      return window.ApiClient.post("/Notification/MarkAllAsRead");
    },

    /**
     * Retrieves student profile contact and enrollment details.
     */
    async getProfile() {
      return window.ApiClient.get("/Student/ProfileData");
    },

    /**
     * Updates student profile contact information.
     * @param {Object} data - { phoneNumber }
     */
    async updateProfile(data) {
      return window.ApiClient.post("/Student/UpdateProfile", data);
    },

    /**
     * Retrieves discussions for a course offering.
     * @param {number} offeringId
     */
    async getDiscussions(offeringId) {
      return window.ApiClient.get(`/Discussion/OfferingDiscussions?offeringId=${encodeURIComponent(offeringId)}`);
    },

    /**
     * Creates a new top-level discussion thread.
     * @param {number} offeringId
     * @param {string} title
     * @param {string} content
     */
    async createDiscussionThread(offeringId, title, content) {
      return window.ApiClient.post("/Discussion/CreateThread", {
        offeringId: Number(offeringId),
        title,
        content
      });
    },

    /**
     * Creates a reply to an existing discussion thread.
     * @param {number} offeringId
     * @param {number} parentDiscussionId
     * @param {string} content
     */
    async createDiscussionReply(offeringId, parentDiscussionId, content) {
      return window.ApiClient.post("/Discussion/CreateReply", {
        offeringId: Number(offeringId),
        parentDiscussionId: Number(parentDiscussionId),
        content
      });
    }
  };

  window.StudentApi = StudentApi;
})(window);
