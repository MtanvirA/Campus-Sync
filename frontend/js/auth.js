// ============================================================================
// Campus Sync - Centralized Authentication & Session Helper
// Connects to ASP.NET Core Identity endpoints:
// - /Account/LoginApi
// - /Account/LogoutApi
// - /Account/CurrentUser
// ============================================================================

(function (window) {
  let currentUserCache = null;
  let hasCheckedAuth = false;

  const Auth = {
    /**
     * Authenticates credentials with ASP.NET Core Identity
     */
    async login(email, password, rememberMe = false) {
      if (!window.ApiClient) {
        throw new Error("ApiClient not initialized.");
      }

      const payload = { email, password, rememberMe };
      const response = await window.ApiClient.post("/Account/LoginApi", payload);

      if (response && response.success) {
        window.ApiClient?.clearCsrfToken?.();
        // Cache user info in memory & sessionStorage for synchronous UI rendering
        currentUserCache = response.user;
        const rawRole = response.user.role || "";
        const normalizedRole = rawRole.toLowerCase() === "classrepresentative" ? "cr" : rawRole.toLowerCase();
        window.sessionStorage.setItem("campusSyncUser", JSON.stringify({
          userId: response.user.userId,
          email: response.user.email,
          name: response.user.fullName,
          fullName: response.user.fullName,
          role: normalizedRole || "student",
          backendRole: response.user.role,
          roles: response.user.roles || [response.user.role],
          initials: response.user.initials || "CS"
        }));

        return response;
      }

      throw new Error((response && response.message) || "Authentication failed.");
    },

    /**
     * Signs out of ASP.NET Core Identity session
     */
    async logout() {
      try {
        if (window.ApiClient) {
          await window.ApiClient.post("/Account/LogoutApi", {});
        }
      } catch (err) {
        console.warn("Logout request failed or backend unreachable:", err);
      } finally {
        window.ApiClient?.clearCsrfToken?.();
        currentUserCache = null;
        hasCheckedAuth = true;
        try {
          window.sessionStorage.clear();
        } catch (e) {
          window.sessionStorage.removeItem("campusSyncUser");
          window.sessionStorage.removeItem("campusSyncConfirmations");
          window.sessionStorage.removeItem("campusSyncReservations");
        }
        // Redirect cleanly to login
        const isInSubfolder = window.location.pathname.split("/").length > 2;
        window.location.href = isInSubfolder ? "../login.html" : "login.html";
      }
    },

    /**
     * Retrieves the authoritative user info from ASP.NET Core backend
     */
    async getCurrentUser(forceRefresh = false) {
      if (currentUserCache && !forceRefresh) {
        return currentUserCache;
      }

      if (!window.ApiClient) {
        return null;
      }

      try {
        const data = await window.ApiClient.get("/Account/CurrentUser");
        if (data && data.isAuthenticated) {
          currentUserCache = data;
          hasCheckedAuth = true;
          // Synchronize sessionStorage
          const rawRole = data.role || "";
          const normalizedRole = rawRole.toLowerCase() === "classrepresentative" ? "cr" : rawRole.toLowerCase();
          window.sessionStorage.setItem("campusSyncUser", JSON.stringify({
            userId: data.userId,
            email: data.email,
            name: data.fullName,
            fullName: data.fullName,
            role: normalizedRole || "student",
            backendRole: data.role,
            roles: data.roles || [data.role],
            initials: data.initials || "CS"
          }));
          return data;
        } else {
          currentUserCache = null;
          hasCheckedAuth = true;
          return null;
        }
      } catch (err) {
        console.warn("Failed to check backend current user:", err);
        currentUserCache = null;
        hasCheckedAuth = true;
        try {
          window.sessionStorage.removeItem("campusSyncUser");
        } catch {
          // ignore storage errors
        }
        return null;
      }
    },

    /**
     * Checks if current user is authenticated
     */
    async isAuthenticated() {
      const user = await this.getCurrentUser();
      return !!(user && (user.isAuthenticated !== false));
    },

    /**
     * Checks if current user has the specified role (case-insensitive) or matches any of an array of roles
     */
    async hasRole(requiredRole) {
      const user = await this.getCurrentUser();
      if (!user) return false;

      const roles = Array.isArray(requiredRole) ? requiredRole.map(r => r.toLowerCase()) : [requiredRole.toLowerCase()];
      const userRole = (user.role || "").toLowerCase();
      const userBackendRole = (user.backendRole || "").toLowerCase();
      const userRoles = Array.isArray(user.roles) ? user.roles.map(r => r.toLowerCase()) : [];

      return roles.some(target => 
        userRole === target ||
        userBackendRole === target ||
        userRoles.includes(target) ||
        (target === "student" && userRole === "cr") || // CR has student baseline access
        (target === "classrepresentative" && (userRole === "cr" || userBackendRole === "cr")) ||
        (target === "administrator" && userRole === "admin")
      );
    },

    /**
     * Lightweight UX guard for role-protected pages.
     * Note: Server-side ASP.NET Core [Authorize] remains the authoritative security barrier.
     */
    async requireRole(requiredRole) {
      const user = await this.getCurrentUser();
      if (!user) {
        const isInSubfolder = window.location.pathname.split("/").length > 2;
        window.location.href = isInSubfolder ? "../login.html" : "login.html";
        return false;
      }

      const hasAccess = await this.hasRole(requiredRole);
      if (!hasAccess) {
        console.warn(`Access denied: Required role ${requiredRole}, but user has role ${user.role || user.backendRole}`);
        // Redirect to appropriate role dashboard or display access denied
        const role = (user.backendRole || user.role || "student").toLowerCase();
        const isInSubfolder = window.location.pathname.split("/").length > 2;
        const prefix = isInSubfolder ? "../" : "";
        if (role === "admin" || role === "administrator") window.location.href = prefix + "admin/dashboard.html";
        else if (role === "teacher") window.location.href = prefix + "teacher/dashboard.html";
        else if (role === "cr" || role === "classrepresentative") window.location.href = prefix + "cr/dashboard.html";
        else window.location.href = prefix + "student/dashboard.html";
        return false;
      }

      return true;
    }
  };

  window.addEventListener("campusSyncUnauthorized", () => {
    currentUserCache = null;
    try {
      window.sessionStorage.removeItem("campusSyncUser");
    } catch {
      // ignore storage errors
    }
    const path = window.location.pathname.toLowerCase();
    const isProtected = ["/admin/", "/teacher/", "/student/", "/cr/"].some(p => path.includes(p));
    if (isProtected) {
      const isInSubfolder = window.location.pathname.split("/").length > 2;
      window.location.href = isInSubfolder ? "../login.html" : "login.html";
    }
  });

  window.Auth = Auth;
})(window);
