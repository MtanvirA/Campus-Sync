document.addEventListener("DOMContentLoaded", () => {
  ensureSharedNavigation();
  bindNavigationEffects();
  enhanceResponsiveTables();
  loadBootstrap();
  const user = JSON.parse(window.sessionStorage.getItem("campusSyncUser") || "null");
  const fallbackRole = ["admin", "teacher", "student", "cr"].find((item) => window.location.pathname.includes(`/${item}/`)) || "student";
  const currentUser = user || {
    name: "Campus Sync User",
    title: "Member",
    initials: "CS"
  };
  const name = document.querySelector("[data-user-name]");
  const role = document.querySelector("[data-user-role]");
  const avatar = document.querySelector("[data-user-avatar]");
  const menuButton = document.querySelector("[data-menu-button]");
  const sidebar = document.querySelector(".sidebar");
  const notificationCount = document.querySelector("[data-notification-count]");
  const topbarInner = document.querySelector(".topbar-inner");
  const sidebarLinks = document.querySelectorAll(".sidebar .sidebar-link");

  if (name) name.textContent = currentUser.name || currentUser.fullName;
  if (role) role.textContent = currentUser.title || currentUser.role || currentUser.backendRole;
  if (avatar) avatar.textContent = currentUser.initials || "CS";

  // Asynchronously synchronize profile with authoritative backend Identity
  if (window.Auth) {
    window.Auth.getCurrentUser().then((authUser) => {
      if (authUser && authUser.isAuthenticated) {
        if (name) name.textContent = authUser.fullName || authUser.email;
        if (role) role.textContent = authUser.role;
        if (avatar) avatar.textContent = authUser.initials || "CS";
      }
    }).catch((err) => {
      console.debug("Backend profile sync check skipped:", err);
    });
  }

  if (menuButton && sidebar) menuButton.addEventListener("click", () => sidebar.classList.toggle("is-open"));
  ensureNotificationPopover();

  if (topbarInner && sidebarLinks.length && !topbarInner.querySelector(".top-nav")) {
    const topNav = document.createElement("nav");
    topNav.className = "top-nav";
    topNav.setAttribute("aria-label", "Primary navigation");
    sidebarLinks.forEach((link) => topNav.appendChild(link.cloneNode(true)));
    topbarInner.insertBefore(topNav, topbarInner.querySelector(".topbar-actions"));
  }

  const profileMenu = document.querySelector(".profile-menu");
  if (profileMenu && !profileMenu.querySelector("[data-logout]")) {
    const logoutButton = document.createElement("button");
    logoutButton.className = "logout-button";
    logoutButton.type = "button";
    logoutButton.textContent = "Log out";
    logoutButton.setAttribute("data-logout", "true");
    logoutButton.setAttribute("data-testid", "nav-logout");
    profileMenu.appendChild(logoutButton);
  }
  document.querySelectorAll("[data-logout]").forEach((logoutButton) => {
    if (logoutButton.dataset.bound === "true") return;
    logoutButton.dataset.bound = "true";
    logoutButton.addEventListener("click", async () => {
      if (window.Auth) {
        await window.Auth.logout();
      } else {
        try { window.sessionStorage.clear(); } catch (e) { window.sessionStorage.removeItem("campusSyncUser"); }
        window.location.href = "../login.html";
      }
    });
  });

  // Note: Confirmations and reservations are handled authoritatively by role-specific modules (e.g. TeacherApi).
  // Obsolete prototype sessionStorage mutators have been retired in Phase 4E.
});

function bindNavigationEffects() {
  document.querySelectorAll(".top-nav .sidebar-link").forEach((link) => {
    link.addEventListener("pointerenter", () => link.classList.add("is-hovered"));
    link.addEventListener("pointerleave", () => link.classList.remove("is-hovered"));
  });
}

function enhanceResponsiveTables() {
  document.querySelectorAll(".table-wrap").forEach((wrap) => {
    if (!wrap.hasAttribute("tabindex")) wrap.setAttribute("tabindex", "0");
    if (!wrap.hasAttribute("role")) wrap.setAttribute("role", "region");
    if (!wrap.hasAttribute("aria-label") && !wrap.hasAttribute("aria-labelledby")) {
      wrap.setAttribute("aria-label", "Data table");
    }
  });
}

function ensureSharedNavigation() {
  const role = getCurrentRole();
  const navItems = getNavigationItems(role).map(([href, icon, label]) => `<a class="sidebar-link${window.location.pathname.endsWith(href) ? " active" : ""}" href="${href}"><i class="${icon}" aria-hidden="true"></i><span>${label}</span></a>`).join("");
  const existingSidebar = document.querySelector(".sidebar");
  const existingTopbar = document.querySelector(".topbar");
  if (existingTopbar) {
    const topbarInner = existingTopbar.querySelector(".topbar-inner");
    let topNav = topbarInner?.querySelector(".top-nav");
    if (topbarInner && !topNav) {
      topNav = document.createElement("nav");
      topNav.className = "top-nav";
      topNav.setAttribute("aria-label", "Primary navigation");
      topbarInner.insertBefore(topNav, topbarInner.querySelector(".topbar-actions"));
    }
    if (topNav) topNav.innerHTML = navItems;
    if (existingSidebar) document.body.classList.add("has-sidebar");
    return;
  }

  const header = document.createElement("header");
  header.className = "topbar";
  header.innerHTML = `<div class="topbar-inner"><a class="brand" href="dashboard.html"><span class="brand-mark">CS</span><span class="brand-name">Campus <span>Sync</span></span></a><nav class="top-nav" aria-label="Primary navigation">${navItems}</nav><div class="topbar-actions"><button class="icon-button" data-testid="notification-bell" aria-label="Notifications"><i class="bi bi-bell" aria-hidden="true"></i><span class="notification-count" data-notification-count data-testid="notification-count"></span></button><div class="profile-menu"><span class="profile-avatar" data-user-avatar></span><span class="profile-info"><strong class="profile-name" data-user-name></strong><span class="profile-role" data-user-role></span></span><button class="logout-button" type="button" data-logout data-testid="nav-logout">Log out</button></div></div></div>`;
  document.body.prepend(header);
  document.body.classList.add("standalone-shell");
}

function getCurrentRole() {
  return ["admin", "teacher", "student", "cr"].find((item) => window.location.pathname.includes(`/${item}/`)) || "student";
}

function getNavigationItems(role) {
  return {
    admin: [["dashboard.html", "bi bi-speedometer2", "Overview"], ["users.html", "bi bi-people", "Users"], ["teachers.html", "bi bi-person-workspace", "Teachers"], ["students.html", "bi bi-mortarboard", "Students"], ["courses.html", "bi bi-journal-text", "Courses"], ["rooms.html", "bi bi-building", "Rooms & labs"], ["schedules.html", "bi bi-calendar3", "Schedules"], ["reservations.html", "bi bi-calendar-check", "Reservations"], ["notices.html", "bi bi-megaphone", "Notices"], ["audit-log.html", "bi bi-clock-history", "Audit log"]],
    teacher: [["dashboard.html", "bi bi-speedometer2", "Overview"], ["schedule.html", "bi bi-calendar-week", "My schedule"], ["confirmations.html", "bi bi-check2-square", "Confirmations"], ["reservations.html", "bi bi-calendar-plus", "Reserve a slot"], ["courses.html", "bi bi-journal-text", "My courses"], ["assignments.html", "bi bi-clipboard-check", "Assignments"], ["resources.html", "bi bi-folder2-open", "Resources"], ["notifications.html", "bi bi-bell", "Notifications"], ["profile.html", "bi bi-person-circle", "Profile"]],
    student: [["dashboard.html", "bi bi-speedometer2", "Overview"], ["timetable.html", "bi bi-calendar3", "Timetable"], ["courses.html", "bi bi-journal-text", "My courses"], ["assignments.html", "bi bi-clipboard-check", "Assignments"], ["resources.html", "bi bi-folder2-open", "Resources"], ["notices.html", "bi bi-megaphone", "Notices"], ["notifications.html", "bi bi-bell", "Notifications"], ["profile.html", "bi bi-person-circle", "Profile"]],
    cr: [["dashboard.html", "bi bi-speedometer2", "Overview"], ["schedule.html", "bi bi-calendar-week", "Class schedule"], ["notices.html", "bi bi-megaphone", "Class notices"], ["notifications.html", "bi bi-bell", "Notifications"], ["profile.html", "bi bi-person-circle", "My profile"], ["../student/dashboard.html", "bi bi-mortarboard", "Student view"]]
  }[role];
}

function loadBootstrap() {
  if (!document.querySelector("[data-bootstrap-css]")) {
    const stylesheet = document.createElement("link");
    stylesheet.rel = "stylesheet";
    stylesheet.href = "https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css";
    stylesheet.setAttribute("data-bootstrap-css", "true");
    document.head.insertBefore(stylesheet, document.head.firstChild);
  }
  if (!document.querySelector("[data-bootstrap-icons]")) {
    const icons = document.createElement("link");
    icons.rel = "stylesheet";
    icons.href = "https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css";
    icons.setAttribute("data-bootstrap-icons", "true");
    document.head.appendChild(icons);
  }
}

function showToast(message, isError = false) {
  let region = document.querySelector(".toast-region");
  if (!region) {
    region = document.createElement("div");
    region.className = "toast-region";
    region.setAttribute("role", "status");
    region.setAttribute("aria-live", "polite");
    document.body.appendChild(region);
  }
  const toast = document.createElement("div");
  toast.className = `app-toast${isError ? " error" : ""}`;
  toast.textContent = message;
  region.appendChild(toast);
  window.setTimeout(() => toast.remove(), 3200);
}

// Reusable UI state helpers for async data fetching
const UiUtils = {
  showToast,
  renderLoading(container, text = "Loading data...") {
    if (!container) return;
    container.innerHTML = `
      <div style="padding:32px; text-align:center; color:var(--color-text-secondary);">
        <div class="spinner-border spinner-border-sm text-primary" role="status" style="margin-right:8px;"></div>
        <span>${text}</span>
      </div>
    `;
  },
  renderError(container, message = "Unable to load data.", retryFn = null) {
    if (!container) return;
    container.innerHTML = `
      <div style="padding:24px; text-align:center; background:#fef2f2; border:1px solid #fecaca; border-radius:8px; color:#991b1b; margin:12px 0;">
        <p style="margin:0 0 8px 0; font-weight:600;">${message}</p>
        ${retryFn ? '<button class="button secondary-button" data-retry-action style="font-size:12px; padding:4px 12px;">Retry</button>' : ''}
      </div>
    `;
    if (retryFn) {
      container.querySelector("[data-retry-action]")?.addEventListener("click", retryFn);
    }
  },
  renderEmpty(container, message = "No records found.") {
    if (!container) return;
    container.innerHTML = `
      <div style="padding:32px; text-align:center; color:var(--color-text-muted);">
        <p style="margin:0; font-size:13px;">${message}</p>
      </div>
    `;
  }
};
window.UiUtils = UiUtils;

async function ensureNotificationPopover() {
  if (window.__campusSyncNotifInit) return;
  const trigger = document.querySelector('[aria-label="Notifications"]');
  if (!trigger) return;
  window.__campusSyncNotifInit = true;

  const countBadge = document.querySelector("[data-notification-count]");

  let popover = document.querySelector("#campus-notifications-popover");
  if (!popover) {
    popover = document.createElement("div");
    popover.id = "campus-notifications-popover";
    popover.className = "notification-popover";
    popover.setAttribute("popover", "auto");
    document.body.appendChild(popover);
  }

  // Ensure trigger attributes are set
  trigger.setAttribute("popovertarget", popover.id);
  trigger.setAttribute("aria-controls", popover.id);

  const escapeHtml = (str) => {
    if (!str) return "";
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#039;");
  };

  const getNotificationLink = () => {
    const path = window.location.pathname.toLowerCase();
    if (path.includes("/admin/")) return "notices.html";
    return "notifications.html";
  };

  let unreadInFlight = false;
  let lastAnnouncedUnread = null;
  let pollDelayMs = 30000;
  let pollTimerId = null;

  let liveRegion = document.getElementById("campus-notif-live");
  if (!liveRegion) {
    liveRegion = document.createElement("div");
    liveRegion.id = "campus-notif-live";
    liveRegion.setAttribute("aria-live", "polite");
    liveRegion.setAttribute("aria-atomic", "true");
    liveRegion.style.cssText = "position:absolute;width:1px;height:1px;overflow:hidden;clip:rect(0 0 0 0);white-space:nowrap;";
    document.body.appendChild(liveRegion);
  }

  const updateUnreadBadge = async () => {
    if (!countBadge || unreadInFlight) return lastAnnouncedUnread ?? 0;
    unreadInFlight = true;
    try {
      if (window.ApiClient) {
        const res = await window.ApiClient.get("/Notification/UnreadCount");
        const count = typeof res?.unreadCount === "number" ? res.unreadCount : (typeof res === "number" ? res : 0);
        countBadge.textContent = count > 0 ? String(count) : "";
        countBadge.style.display = count > 0 ? "" : "none";
        trigger.setAttribute("aria-label", count > 0 ? `Notifications (${count} unread)` : "Notifications");
        trigger.title = count > 0 ? `${count} unread notifications` : "Notifications";
        if (lastAnnouncedUnread !== null && lastAnnouncedUnread !== count) {
          liveRegion.textContent = count > 0 ? `${count} unread notification${count === 1 ? "" : "s"}.` : "All notifications read.";
        }
        lastAnnouncedUnread = count;
        pollDelayMs = 30000;
        return count;
      }
    } catch (e) {
      console.warn("Could not fetch authoritative unread notification count:", e);
      pollDelayMs = Math.min(pollDelayMs * 2, 120000);
      trigger.title = "Unable to check notifications";
    } finally {
      unreadInFlight = false;
    }
    return null;
  };

  const scheduleNextPoll = () => {
    if (pollTimerId) clearTimeout(pollTimerId);
    if (document.hidden) return;
    pollTimerId = setTimeout(async () => {
      await updateUnreadBadge();
      scheduleNextPoll();
    }, pollDelayMs);
  };

  document.addEventListener("visibilitychange", async () => {
    if (!document.hidden) {
      await updateUnreadBadge();
      scheduleNextPoll();
    } else if (pollTimerId) {
      clearTimeout(pollTimerId);
      pollTimerId = null;
    }
  });

  window.CampusSyncNotifications = {
    refreshUnreadCount: async () => {
      const c = await updateUnreadBadge();
      scheduleNextPoll();
      return c;
    }
  };

  const renderPopover = async () => {
    const linkHref = getNotificationLink();
    const linkText = linkHref === "notices.html" ? "View all notices &rarr;" : "View all notifications &rarr;";

    // Update authoritative badge
    const authoritativeUnread = await updateUnreadBadge();

    // Fetch latest 5 real notifications
    let notifications = null;
    let fetchError = null;

    try {
      if (window.ApiClient) {
        const res = await window.ApiClient.get("/Notification/List?limit=5");
        if (Array.isArray(res)) {
          notifications = res;
        } else if (res && Array.isArray(res.data)) {
          notifications = res.data;
        } else {
          notifications = [];
        }
      }
    } catch (err) {
      fetchError = err;
      console.warn("Could not fetch notification list:", err);
    }

    if (fetchError || notifications === null) {
      popover.innerHTML = `
        <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:8px; border-bottom:1px solid var(--color-border); padding-bottom:6px;">
          <strong>Notifications</strong>
          <span class="status-badge danger" style="font-size:10px;">Unavailable</span>
        </div>
        <div class="popover-items-list" style="max-height:220px; overflow-y:auto; padding:12px 0; text-align:center; color:var(--color-danger, #ef4444); font-size:12px;">
          <p style="margin-bottom:8px;">Unable to load notifications at this time.</p>
          <button type="button" class="button secondary-button" data-retry-popover style="padding:4px 10px; font-size:11px;">Retry</button>
        </div>
        <a href="${linkHref}" style="margin-top:8px; font-weight:700; color:var(--color-primary); text-decoration:none; display:inline-block; font-size:12px;">${linkText}</a>
      `;
      popover.querySelector("[data-retry-popover]")?.addEventListener("click", () => renderPopover());
      return;
    }

    const items = notifications.slice(0, 5).map(n => {
      const title = n.title || "Notification";
      const message = n.message || "";
      const timeStr = n.createdAtDhaka || n.timeAgo || (n.createdAt ? new Date(n.createdAt).toLocaleString("en-GB", { timeZone: "Asia/Dhaka" }) + " BST" : "Recent");
      const isUnread = !n.isRead;
      const targetUrl = (n.targetUrl && String(n.targetUrl).startsWith("/")) ? n.targetUrl : linkHref;

      return `
        <a href="${escapeHtml(targetUrl)}" data-notif-link="${escapeHtml(n.notificationId || "")}" data-notif-unread="${isUnread ? "1" : "0"}" style="display:block; text-decoration:none; border-bottom:1px solid #edf0f4; padding:7px 4px; border-radius:4px; ${isUnread ? 'font-weight:600; background:#f8fafc;' : ''}">
          <strong style="display:block; font-size:12px; color:var(--color-text);">${escapeHtml(title)}</strong>
          <span style="display:block; font-size:11px; color:var(--color-text-secondary); font-weight:normal; margin-top:2px;">${escapeHtml(message)}</span>
          <small style="color:var(--color-text-muted); font-size:10px; font-weight:normal;">${escapeHtml(timeStr)}</small>
        </a>
      `;
    }).join("");

    const badgeLabel = typeof authoritativeUnread === "number" && authoritativeUnread > 0 ? `${authoritativeUnread} unread` : "All caught up";
    const badgeClass = typeof authoritativeUnread === "number" && authoritativeUnread > 0 ? "info" : "";

    popover.innerHTML = `
      <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:8px; border-bottom:1px solid var(--color-border); padding-bottom:6px;">
        <strong>Notifications</strong>
        <span class="status-badge ${badgeClass}" style="font-size:10px;">${badgeLabel}</span>
      </div>
      <div class="popover-items-list" style="max-height:220px; overflow-y:auto;">
        ${items || '<span style="color:var(--color-text-muted); font-size:12px; display:block; padding:12px 0; text-align:center;">No notifications</span>'}
      </div>
      <a href="${linkHref}" style="margin-top:8px; font-weight:700; color:var(--color-primary); text-decoration:none; display:inline-block; font-size:12px;">${linkText}</a>
    `;

    popover.querySelectorAll("[data-notif-link]").forEach(el => {
      el.addEventListener("click", async () => {
        const nid = el.getAttribute("data-notif-link");
        const wasUnread = el.getAttribute("data-notif-unread") === "1";
        if (nid && wasUnread && window.ApiClient) {
          try {
            await window.ApiClient.post(`/Notification/MarkAsRead?notificationId=${encodeURIComponent(nid)}`, {});
          } catch {
            // Non-blocking on navigation
          }
        }
      });
    });
  };

  // Initial badge update and bounded 30s visibility-aware polling
  await updateUnreadBadge();
  scheduleNextPoll();

  // Attach popover toggle listener to refresh on open (idempotent guard)
  if (!trigger.dataset.popoverBound) {
    trigger.dataset.popoverBound = "true";
    trigger.addEventListener("click", () => {
      renderPopover();
    });
  }

  // Idempotent document-level listeners for state changes
  if (!window._campusSyncNotificationListenersBound) {
    window._campusSyncNotificationListenersBound = true;
    const refreshHandler = () => {
      if (document.querySelector("#campus-notifications-popover")) {
        renderPopover();
      } else {
        updateUnreadBadge();
      }
    };
    window.addEventListener("campusSyncNotificationAdded", refreshHandler);
    window.addEventListener("campusSyncStateChange", refreshHandler);
  }
}

window.ensureNotificationPopover = ensureNotificationPopover;
