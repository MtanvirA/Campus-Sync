document.addEventListener("DOMContentLoaded", async () => {
  refreshLocalStyles();
  const loginForm = document.querySelector("[data-login-form]");
  const emailInput = document.querySelector("#email");
  const passwordInput = document.querySelector("#password");
  const message = document.querySelector("[data-form-message]");

  // If already authenticated with real backend, redirect to user's dashboard
  if (window.Auth) {
    try {
      const currentUser = await window.Auth.getCurrentUser();
      if (currentUser && currentUser.isAuthenticated) {
        const primaryRole = (currentUser.role || currentUser.backendRole || "").toLowerCase();
        const route = (window.CampusSyncConfig && window.CampusSyncConfig.DASHBOARD_ROUTES[currentUser.role])
          || `${primaryRole}/dashboard.html`;
        window.location.href = route;
        return;
      }
    } catch {
      // Ignore background check failure on login page
    }
  }

  if (!loginForm) return;

  loginForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const email = loginForm.elements.email.value.trim();
    const password = loginForm.elements.password.value;
    const rememberMe = loginForm.elements.remember ? loginForm.elements.remember.checked : false;
    const submitBtn = loginForm.querySelector("button[type='submit']");

    if (!email || !password) {
      message.textContent = "Enter your university email and password to continue.";
      message.className = "form-message form-message-error";
      return;
    }

    message.textContent = "Authenticating with Campus Sync...";
    message.className = "form-message form-message-info";
    if (submitBtn) submitBtn.disabled = true;

    // 1. Attempt authoritative ASP.NET Core Identity authentication
    if (window.Auth) {
      try {
        const result = await window.Auth.login(email, password, rememberMe);
        if (result && result.success) {
          message.textContent = "Signed in successfully. Redirecting...";
          message.className = "form-message form-message-success";
          window.location.href = result.redirectUrl || "index.html";
          return;
        }
      } catch (err) {
        if (submitBtn) submitBtn.disabled = false;
        // If the error is 401 Unauthorized or 400 Bad Request, display clean message
        if (err.status === 401 || err.status === 400) {
          message.textContent = err.message || "Invalid university email or password.";
          message.className = "form-message form-message-error";
          return;
        } else if (err.status === 423) {
          message.textContent = "This account is temporarily locked due to multiple failed login attempts.";
          message.className = "form-message form-message-error";
          return;
        }
        console.warn("Backend authentication error:", err);
        message.textContent = err.message || "Unable to sign in. Please verify your connection.";
        message.className = "form-message form-message-error";
        return;
      }
    }

    if (submitBtn) submitBtn.disabled = false;
    message.textContent = "Authentication service is currently unavailable. Please verify your connection.";
    message.className = "form-message form-message-error";
  });
});

function refreshLocalStyles() {
  document.querySelectorAll('link[rel="stylesheet"]').forEach((stylesheet) => {
    if (!stylesheet.href.startsWith(window.location.origin)) return;
    const url = new URL(stylesheet.href);
    url.searchParams.set("v", "campus-sync-ui-20261002-5");
    stylesheet.href = url.toString();
  });
}
