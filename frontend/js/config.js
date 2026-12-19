// ============================================================================
// Campus Sync - Centralized Frontend Configuration
// ============================================================================

(function (window) {
  // Determine if frontend is running on the same origin as ASP.NET Core or via Live Server / file
  const isHttp = window.location.protocol === "http:" || window.location.protocol === "https:";
  const isDefaultAspnetPort = window.location.port === "5000" || window.location.port === "5001" || window.location.port === "7000" || window.location.port === "7001";

  // If served directly by ASP.NET Core on the same origin (any port, e.g. 5200, 5000, 5192), relative URLs ("") are preferred.
  // If running on a separate dev server (e.g., Live Server on port 5500, Vite on 3000, Webpack on 8080), target backend URL.
  const isDevToolPort = window.location.port === "5500" || window.location.port === "3000" || window.location.port === "8080";
  const devBackendUrl = "http://localhost:5200";

  let baseUrl = "";
  if (!isHttp) {
    baseUrl = devBackendUrl;
  } else if (isDevToolPort) {
    baseUrl = devBackendUrl;
  } else {
    baseUrl = "";
  }

  window.CampusSyncConfig = {
    API_BASE_URL: baseUrl,
    COOKIE_NAME: "CampusSync.Auth",
    CSRF_HEADER: "X-CSRF-TOKEN",
    ROLES: {
      ADMIN: "Administrator",
      TEACHER: "Teacher",
      STUDENT: "Student",
      CR: "ClassRepresentative"
    },
    DASHBOARD_ROUTES: {
      Administrator: "admin/dashboard.html",
      Teacher: "teacher/dashboard.html",
      Student: "student/dashboard.html",
      ClassRepresentative: "cr/dashboard.html"
    }
  };
})(window);
