// ============================================================================
// Campus Sync - Centralized API Client
// Standardized fetch wrapper handling GET, POST, PUT, DELETE, JSON parsing,
// Antiforgery (CSRF) tokens, cookie credentials, and structured error responses.
// ============================================================================

(function (window) {
  let cachedCsrfToken = null;

  class ApiError extends Error {
    constructor(status, statusText, data) {
      const message = (data && (data.message || data.error)) || `API Error: ${status} ${statusText}`;
      super(message);
      this.name = "ApiError";
      this.status = status;
      this.statusText = statusText;
      this.data = data;
    }
  }

  const ApiClient = {
    /**
     * Resolves the full URL based on CampusSyncConfig
     */
    resolveUrl(endpoint) {
      if (!endpoint) return "";
      if (/^https?:\/\//i.test(endpoint)) {
        return endpoint;
      }
      const base = (window.CampusSyncConfig && window.CampusSyncConfig.API_BASE_URL) || "";
      if (!endpoint.startsWith("/")) {
        endpoint = "/" + endpoint;
      }
      return `${base}${endpoint}`;
    },

    /**
     * Clears the cached Anti-Forgery CSRF token (e.g. on auth transitions)
     */
    clearCsrfToken() {
      cachedCsrfToken = null;
    },

    /**
     * Fetches or retrieves cached Anti-Forgery CSRF Token
     */
    async getCsrfToken(forceRefresh = false) {
      if (cachedCsrfToken && !forceRefresh) {
        return cachedCsrfToken;
      }
      try {
        const url = this.resolveUrl("/Account/CsrfToken");
        const res = await fetch(url, {
          method: "GET",
          credentials: "include",
          headers: { "Accept": "application/json" }
        });
        if (res.ok) {
          const data = await res.json();
          cachedCsrfToken = data.token;
          return cachedCsrfToken;
        }
      } catch (err) {
        console.warn("Could not retrieve CSRF token:", err);
      }
      return null;
    },

    /**
     * Core request method
     */
    async request(endpoint, options = {}) {
      const url = this.resolveUrl(endpoint);
      const headers = {
        "Accept": "application/json",
        ...(options.headers || {})
      };

      const method = (options.method || "GET").toUpperCase();

      // Attach CSRF token for state-changing HTTP methods
      if (["POST", "PUT", "PATCH", "DELETE"].includes(method)) {
        const token = await this.getCsrfToken();
        const headerName = (window.CampusSyncConfig && window.CampusSyncConfig.CSRF_HEADER) || "X-CSRF-TOKEN";
        if (token && !headers[headerName]) {
          headers[headerName] = token;
        }
      }

      // Serialize body to JSON if it's an object and not already FormData/string
      let body = options.body;
      if (body && typeof body === "object" && !(body instanceof FormData) && !(body instanceof URLSearchParams)) {
        headers["Content-Type"] = "application/json";
        body = JSON.stringify(body);
      }

      const fetchConfig = {
        method,
        headers,
        body,
        credentials: "include" // Ensure ASP.NET Identity auth cookie is included
      };

      let response;
      try {
        response = await fetch(url, fetchConfig);
      } catch (networkError) {
        throw new ApiError(0, "Network Failure", {
          message: "Unable to connect to the Campus Sync backend. Check your connection or verify the server is running."
        });
      }

      // Retry once if a cached CSRF token became stale (400 Bad Request)
      if (response.status === 400 && ["POST", "PUT", "PATCH", "DELETE"].includes(method) && !options._csrfRetried) {
        const refreshedToken = await this.getCsrfToken(true);
        if (refreshedToken) {
          const headerName = (window.CampusSyncConfig && window.CampusSyncConfig.CSRF_HEADER) || "X-CSRF-TOKEN";
          const retryHeaders = { ...headers, [headerName]: refreshedToken };
          return this.request(endpoint, { ...options, headers: retryHeaders, _csrfRetried: true });
        }
      }

      // Parse JSON if response is JSON, else fallback to text
      let data = null;
      const contentType = response.headers.get("content-type");
      if (contentType && contentType.includes("application/json")) {
        try {
          data = await response.json();
        } catch {
          data = null;
        }
      } else {
        try {
          const text = await response.text();
          data = { raw: text };
        } catch {
          data = null;
        }
      }

      if (!response.ok) {
        // Specific error categorization
        const err = new ApiError(response.status, response.statusText, data);

        if (response.status === 401) {
          // Fire event so app/auth can respond (e.g. redirect to login if on protected page)
          window.dispatchEvent(new CustomEvent("campusSyncUnauthorized", { detail: { endpoint } }));
        } else if (response.status === 403) {
          window.dispatchEvent(new CustomEvent("campusSyncForbidden", { detail: { endpoint } }));
        }

        throw err;
      }

      return data;
    },

    get(endpoint, headers = {}) {
      return this.request(endpoint, { method: "GET", headers });
    },

    post(endpoint, body, headers = {}) {
      return this.request(endpoint, { method: "POST", body, headers });
    },

    put(endpoint, body, headers = {}) {
      return this.request(endpoint, { method: "PUT", body, headers });
    },

    postForm(endpoint, params = {}, headers = {}) {
      const searchParams = new URLSearchParams();
      for (const [key, val] of Object.entries(params)) {
        if (val !== undefined && val !== null) {
          searchParams.append(key, val);
        }
      }
      return this.request(endpoint, {
        method: "POST",
        body: searchParams,
        headers: {
          "Content-Type": "application/x-www-form-urlencoded",
          ...headers
        }
      });
    },

    upload(endpoint, formData, headers = {}) {
      return this.request(endpoint, {
        method: "POST",
        body: formData,
        headers
      });
    },

    delete(endpoint, headers = {}) {
      return this.request(endpoint, { method: "DELETE", headers });
    }
  };

  window.ApiClient = ApiClient;
  window.ApiError = ApiError;
})(window);
