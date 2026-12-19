/**
 * Campus Sync - Class Representative (CR) API Client Module
 * Provides unified, authenticated access to the real ASP.NET Core backend for CR operations.
 */
(function (window) {
  "use strict";

  const CrApi = {
    /**
     * Retrieves CR dashboard metrics and section schedules.
     */
    async getDashboard() {
      return window.ApiClient.get("/CR/DashboardData");
    },

    /**
     * Retrieves the schedule for the section represented by the CR.
     * @param {string} [day] - Optional day filter (e.g. 'Sunday')
     */
    async getSectionSchedule(day) {
      const q = day && day !== "all" ? `?day=${encodeURIComponent(day)}` : "";
      return window.ApiClient.get(`/CR/SectionSchedule${q}`);
    },

    /**
     * Retrieves enrolled course offerings for the CR.
     */
    async getMyCourses() {
      return window.ApiClient.get("/Course/MyCourses");
    },

    /**
     * Retrieves full course workspace.
     * @param {number} offeringId
     */
    async getCourseWorkspace(offeringId) {
      return window.ApiClient.get(`/Course/Workspace?offeringId=${encodeURIComponent(offeringId)}`);
    },

    /**
     * Retrieves notices published for the CR's represented section.
     */
    async getSectionNotices() {
      return window.ApiClient.get("/CR/SectionNotices");
    },

    /**
     * Publishes a notice for the represented section (BR-08 enforced).
     * @param {Object} payload - { title, body, audienceScope: 'Section', sectionId }
     */
    async createNotice(payload) {
      return window.ApiClient.post("/Notice/Create", payload);
    },

    /**
     * Deactivates a notice authored by the CR.
     * @param {number} id
     */
    async deactivateNotice(id) {
      return window.ApiClient.postForm("/Notice/Deactivate", { id });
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
     * Marks all notifications as read.
     */
    async markAllNotificationsRead() {
      return window.ApiClient.post("/Notification/MarkAllAsRead");
    },

    /**
     * Retrieves CR profile details.
     */
    async getProfile() {
      return window.ApiClient.get("/CR/ProfileData");
    },

    /**
     * Updates CR profile contact details.
     * @param {Object} data - { phoneNumber }
     */
    async updateProfile(data) {
      return window.ApiClient.post("/CR/UpdateProfile", data);
    }
  };

  window.CrApi = CrApi;
})(window);
