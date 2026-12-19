document.addEventListener("DOMContentLoaded", () => {
  ensureSharedNavigation();
  enhanceResponsiveTables();

  const user = JSON.parse(window.sessionStorage.getItem("campusSyncUser") || "null");
  const currentUser = user || {
    name: "Campus Sync User",
    title: "Member",
    initials: "CS"
  };

  const name = document.querySelector("[data-user-name]");
  const role = document.querySelector("[data-user-role]");
  const avatar = document.querySelector("[data-user-avatar]");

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

  ensureNotificationPopover();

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
        try { window.sessionStorage.clear(); } catch { window.sessionStorage.removeItem("campusSyncUser"); }
        window.location.href = "../login.html";
      }
    });
  });
});

function enhanceResponsiveTables() {
  document.querySelectorAll(".table-wrap").forEach((wrap) => {
    if (!wrap.hasAttribute("tabindex")) wrap.setAttribute("tabindex", "0");
    if (!wrap.hasAttribute("role")) wrap.setAttribute("role", "region");
    if (!wrap.hasAttribute("aria-label") && !wrap.hasAttribute("aria-labelledby")) {
      wrap.setAttribute("aria-label", "Data table");
    }
  });
}

function getCurrentRole() {
  return ["admin", "teacher", "student", "cr"].find((item) => window.location.pathname.includes(`/${item}/`)) || "student";
}

function getRoleMeta(role) {
  return {
    admin: { label: "Administrator", scope: null },
    teacher: { label: "Teacher workspace", scope: null },
    student: { label: "Student workspace", scope: null },
    cr: { label: "Class representative", scope: "Section-scoped · BR-08" }
  }[role] || { label: "Workspace", scope: null };
}

function getNavIcon(name) {
  const attrs = 'class="sidebar-icon" viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"';
  const paths = {
    overview: '<rect x="3" y="3" width="6" height="6" rx="1"/><rect x="11" y="3" width="6" height="4" rx="1"/><rect x="11" y="9" width="6" height="8" rx="1"/><rect x="3" y="11" width="6" height="6" rx="1"/>',
    calendar: '<rect x="3" y="4" width="14" height="13" rx="1.5"/><path d="M3 8h14M7 2.5v3M13 2.5v3"/>',
    check: '<rect x="3" y="4" width="14" height="13" rx="1.5"/><path d="M6.5 10.5l2.5 2.5 4.5-5"/>',
    plusCal: '<rect x="3" y="4" width="14" height="13" rx="1.5"/><path d="M3 8h14M10 10.5v4M8 12.5h4"/>',
    courses: '<path d="M4 3.5h9a2 2 0 0 1 2 2v11H6a2 2 0 0 1-2-2v-11z"/><path d="M4 14.5h11M7.5 7.5h4.5"/>',
    assignments: '<rect x="4" y="3" width="12" height="14" rx="1.5"/><path d="M7.5 7.5h5M7.5 10.5h5M7.5 13.5h3"/>',
    resources: '<path d="M3 6a1.5 1.5 0 0 1 1.5-1.5h4l1.5 2h5.5A1.5 1.5 0 0 1 17 8v7a1.5 1.5 0 0 1-1.5 1.5h-11A1.5 1.5 0 0 1 3 15V6z"/>',
    notices: '<path d="M4 9v2a1 1 0 0 0 1 1h2l6 3.5V4.5L7 8H5a1 1 0 0 0-1 1z"/><path d="M15.5 7.5a3.5 3.5 0 0 1 0 5"/>',
    bell: '<path d="M10 3a4.5 4.5 0 0 0-4.5 4.5V11l-1.5 2.5h12L14.5 11V7.5A4.5 4.5 0 0 0 10 3z"/><path d="M8.5 15.5a1.5 1.5 0 0 0 3 0"/>',
    users: '<circle cx="8" cy="7" r="2.5"/><path d="M3.5 16a4.5 4.5 0 0 1 9 0"/><circle cx="14" cy="7.5" r="2"/><path d="M13 12.2a3.5 3.5 0 0 1 3.5 3.8"/>',
    teacher: '<rect x="3" y="4" width="14" height="9.5" rx="1.2"/><path d="M7 16.5l3-3 3 3M6.5 8h4M6.5 10.5h6"/>',
    student: '<path d="M2.5 8.5L10 4.5l7.5 4L10 12.5l-7.5-4z"/><path d="M5.5 10.2v3.8c1.3 1.2 3 1.8 4.5 1.8s3.2-.6 4.5-1.8v-3.8"/>',
    rooms: '<path d="M4 16.5V4.5a1 1 0 0 1 1-1h6a1 1 0 0 1 1 1v12M12 8.5h3a1 1 0 0 1 1 1v7M2.5 16.5h15"/><path d="M6.5 6.5h3M6.5 9.5h3M6.5 12.5h3"/>',
    audit: '<circle cx="10" cy="10" r="7"/><path d="M10 6v4.2l2.8 1.8"/>',
    profile: '<circle cx="10" cy="7.2" r="2.8"/><path d="M4.5 16.2a5.5 5.5 0 0 1 11 0"/>',
    menu: '<path d="M3.5 5.5h13M3.5 10h13M3.5 14.5h13"/>',
    close: '<path d="M5 5l10 10M15 5L5 15"/>',
    shield: '<path d="M10 2.8l6 2.5v4.5c0 3.7-2.6 6.2-6 7.4-3.4-1.2-6-3.7-6-7.4V5.3l6-2.5z"/><path d="M7.8 10l1.6 1.6 3-3.2"/>'
  };
  return `<svg ${attrs}>${paths[name] || paths.overview}</svg>`;
}

function getNavigationGroups(role) {
  return {
    admin: [
      {
        label: "Overview",
        items: [
          ["dashboard.html", "overview", "Overview"]
        ]
      },
      {
        label: "Academic",
        items: [
          ["schedules.html", "calendar", "Schedules"],
          ["courses.html", "courses", "Courses"],
          ["rooms.html", "rooms", "Rooms & labs"],
          ["reservations.html", "check", "Reservations"]
        ]
      },
      {
        label: "People",
        items: [
          ["users.html", "users", "Users"],
          ["teachers.html", "teacher", "Teachers"],
          ["students.html", "student", "Students"]
        ]
      },
      {
        label: "Governance",
        items: [
          ["notices.html", "notices", "Notices"],
          ["audit-log.html", "audit", "Audit log"]
        ]
      }
    ],
    teacher: [
      {
        label: "Daily teaching",
        items: [
          ["dashboard.html", "overview", "Overview"],
          ["confirmations.html", "check", "Confirmations"],
          ["reservations.html", "plusCal", "Reserve a slot"],
          ["schedule.html", "calendar", "My schedule"]
        ]
      },
      {
        label: "Coursework",
        items: [
          ["courses.html", "courses", "My courses"],
          ["assignments.html", "assignments", "Assignments"],
          ["resources.html", "resources", "Resources"]
        ]
      },
      {
        label: "Account",
        items: [
          ["notifications.html", "bell", "Notifications"],
          ["profile.html", "profile", "Profile"]
        ]
      }
    ],
    student: [
      {
        label: "Academics",
        items: [
          ["dashboard.html", "overview", "Overview"],
          ["timetable.html", "calendar", "Timetable"],
          ["courses.html", "courses", "My courses"]
        ]
      },
      {
        label: "Coursework",
        items: [
          ["assignments.html", "assignments", "Assignments"],
          ["resources.html", "resources", "Resources"],
          ["notices.html", "notices", "Notices"]
        ]
      },
      {
        label: "Account",
        items: [
          ["notifications.html", "bell", "Notifications"],
          ["profile.html", "profile", "Profile"]
        ]
      }
    ],
    cr: [
      {
        label: "Class coordination",
        items: [
          ["dashboard.html", "overview", "Overview"],
          ["schedule.html", "calendar", "Class schedule"],
          ["notices.html", "notices", "Class notices"],
          ["notifications.html", "bell", "Notifications"]
        ]
      },
      {
        label: "Account",
        items: [
          ["profile.html", "profile", "My profile"],
          ["../student/dashboard.html", "student", "Student view"]
        ]
      }
    ]
  }[role] || [];
}

function isRouteActive(href) {
  const path = window.location.pathname.toLowerCase();
  if (href.startsWith("../")) {
    return false;
  }
  return path.endsWith(`/${href.toLowerCase()}`);
}

function ensureSharedNavigation() {
  const role = getCurrentRole();
  const meta = getRoleMeta(role);
  const groups = getNavigationGroups(role);

  const navHtml = groups.map((group) => {
    const links = group.items.map(([href, iconKey, label]) => {
      const active = isRouteActive(href);
      return `<a class="sidebar-link${active ? " active" : ""}" href="${href}"${active ? ' aria-current="page"' : ""}>${getNavIcon(iconKey)}<span>${label}</span></a>`;
    }).join("");
    return `<div class="sidebar-section"><p class="sidebar-label">${group.label}</p><nav class="sidebar-nav" aria-label="${group.label}">${links}</nav></div>`;
  }).join("");

  const scopeHtml = meta.scope
    ? `<div class="sidebar-scope">${getNavIcon("shield")}<div><strong>CR Workspace</strong><span>${meta.scope}</span></div></div>`
    : "";

  const sidebarContent = `
    <div class="sidebar-header">
      <a class="brand" href="dashboard.html">
        <span class="brand-mark">CS</span>
        <span class="brand-name">Campus <span>Sync</span></span>
      </a>
      <button type="button" class="sidebar-close-button" data-sidebar-close aria-label="Close navigation menu">
        ${getNavIcon("close")}
      </button>
    </div>
    ${scopeHtml}
    <div class="sidebar-body">${navHtml}</div>
  `;

  // Create or normalize persistent sidebar element
  let sidebar = document.querySelector(".sidebar");
  const hasAppLayout = Boolean(document.querySelector(".app-layout"));
  if (!sidebar) {
    sidebar = document.createElement("aside");
    document.body.prepend(sidebar);
  }
  sidebar.id = "campus-sidebar";
  sidebar.className = "sidebar";
  sidebar.setAttribute("aria-label", "Main navigation");
  sidebar.innerHTML = sidebarContent;

  // Create or normalize topbar element
  let topbar = document.querySelector(".topbar");
  const topbarScopePill = meta.scope
    ? `<span class="topbar-scope-pill">${meta.scope}</span>`
    : "";

  if (!topbar) {
    topbar = document.createElement("header");
    topbar.className = "topbar";
    topbar.innerHTML = `
      <div class="topbar-inner">
        <div class="topbar-leading">
          <button type="button" class="icon-button mobile-menu-button" data-menu-button aria-expanded="false" aria-controls="campus-sidebar" aria-label="Open navigation menu">${getNavIcon("menu")}</button>
          <a class="brand topbar-brand-mobile" href="dashboard.html"><span class="brand-mark">CS</span><span class="brand-name">Campus <span>Sync</span></span></a>
          <span class="topbar-context">${meta.label}${topbarScopePill}</span>
        </div>
        <div class="topbar-actions">
          <button type="button" class="icon-button" data-testid="notification-bell" aria-label="Notifications">${getNavIcon("bell")}<span class="notification-count" data-notification-count data-testid="notification-count"></span></button>
          <div class="profile-menu">
            <span class="profile-avatar" data-user-avatar>CS</span>
            <span class="profile-info">
              <strong class="profile-name" data-user-name>Campus Sync User</strong>
              <span class="profile-role" data-user-role>${meta.label}</span>
            </span>
            <button class="logout-button" type="button" data-logout data-testid="nav-logout">Log out</button>
          </div>
        </div>
      </div>
    `;
    document.body.prepend(topbar);
  } else {
    const inner = topbar.querySelector(".topbar-inner");
    if (inner) {
      // Remove legacy horizontal pill bar
      inner.querySelector(".top-nav")?.remove();

      let leading = inner.querySelector(".topbar-leading");
      if (!leading) {
        leading = document.createElement("div");
        leading.className = "topbar-leading";
        const menuBtn = inner.querySelector("[data-menu-button]");
        const brand = inner.querySelector(".brand");
        if (menuBtn) leading.appendChild(menuBtn);
        if (brand) leading.appendChild(brand);
        inner.prepend(leading);
      }

      const menuBtn = leading.querySelector("[data-menu-button]");
      if (menuBtn) {
        menuBtn.type = "button";
        menuBtn.innerHTML = getNavIcon("menu");
        menuBtn.setAttribute("aria-expanded", "false");
        menuBtn.setAttribute("aria-controls", "campus-sidebar");
        menuBtn.setAttribute("aria-label", "Open navigation menu");
      }

      const brand = leading.querySelector(".brand");
      if (brand) {
        brand.classList.add("topbar-brand-mobile");
      }

      if (!leading.querySelector(".topbar-context")) {
        const ctx = document.createElement("span");
        ctx.className = "topbar-context";
        ctx.innerHTML = `${meta.label}${topbarScopePill}`;
        leading.appendChild(ctx);
      }

      // Replace emoji bell with inline SVG icon while preserving badge & test hooks
      const bellBtn = inner.querySelector('[aria-label^="Notifications"]');
      if (bellBtn) {
        const existingBadge = bellBtn.querySelector("[data-notification-count]");
        const badgeHtml = existingBadge ? existingBadge.outerHTML : '<span class="notification-count" data-notification-count data-testid="notification-count"></span>';
        bellBtn.type = "button";
        if (!bellBtn.hasAttribute("data-testid")) bellBtn.setAttribute("data-testid", "notification-bell");
        bellBtn.innerHTML = `${getNavIcon("bell")}${badgeHtml}`;
      }
    }
  }

  // Create scrim for mobile slide-over drawer
  let scrim = document.querySelector("[data-sidebar-scrim]");
  if (!scrim) {
    scrim = document.createElement("div");
    scrim.className = "sidebar-scrim";
    scrim.setAttribute("data-sidebar-scrim", "true");
    scrim.hidden = true;
    document.body.appendChild(scrim);
  }

  document.body.classList.add("cs-shell");
  if (!hasAppLayout) {
    document.body.classList.add("cs-standalone-main");
  }

  bindMobileDrawer(sidebar, topbar, scrim);
}

function bindMobileDrawer(sidebar, topbar, scrim) {
  if (sidebar.dataset.drawerBound === "true") return;
  sidebar.dataset.drawerBound = "true";

  const menuButton = document.querySelector("[data-menu-button]");
  const closeButton = sidebar.querySelector("[data-sidebar-close]");
  const desktopMq = window.matchMedia("(min-width: 1024px)");

  const getBackgroundElements = () => [
    topbar,
    document.querySelector("main")
  ].filter(Boolean);

  const setDrawerState = (open, returnFocus = false) => {
    const isMobile = !desktopMq.matches;
    const shouldOpen = open && isMobile;

    sidebar.classList.toggle("is-open", shouldOpen);
    scrim.hidden = !shouldOpen;
    document.body.classList.toggle("nav-drawer-open", shouldOpen);
    if (menuButton) menuButton.setAttribute("aria-expanded", String(shouldOpen));

    getBackgroundElements().forEach((el) => {
      if (shouldOpen) {
        el.setAttribute("inert", "");
      } else {
        el.removeAttribute("inert");
      }
    });

    if (shouldOpen) {
      const target = closeButton || sidebar.querySelector(".sidebar-link");
      if (target) target.focus();
    } else if (returnFocus && menuButton) {
      menuButton.focus();
    }
  };

  if (menuButton) {
    menuButton.addEventListener("click", () => {
      setDrawerState(!sidebar.classList.contains("is-open"), false);
    });
  }

  if (closeButton) {
    closeButton.addEventListener("click", () => setDrawerState(false, true));
  }

  scrim.addEventListener("click", () => setDrawerState(false, true));

  sidebar.querySelectorAll(".sidebar-link").forEach((link) => {
    link.addEventListener("click", () => {
      if (!desktopMq.matches) setDrawerState(false, false);
    });
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && sidebar.classList.contains("is-open")) {
      event.preventDefault();
      setDrawerState(false, true);
    }
  });

  desktopMq.addEventListener("change", (event) => {
    if (event.matches && sidebar.classList.contains("is-open")) {
      setDrawerState(false, false);
    }
  });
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
        <div class="spinner-border spinner-border-sm" role="status" style="margin-right:8px;"></div>
        <span>${text}</span>
      </div>
    `;
  },
  renderError(container, message = "Unable to load data.", retryFn = null) {
    if (!container) return;
    container.innerHTML = `
      <div style="padding:24px; text-align:center; background:var(--cs-danger-soft); border:1px solid var(--cs-danger-border); border-radius:var(--cs-radius-control); color:var(--cs-danger); margin:12px 0;">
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
  const trigger = document.querySelector('[aria-label^="Notifications"]');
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

    const authoritativeUnread = await updateUnreadBadge();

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
        <div class="popover-items-list" style="max-height:220px; overflow-y:auto; padding:12px 0; text-align:center; color:var(--color-danger); font-size:12px;">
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
        <a href="${escapeHtml(targetUrl)}" data-notif-link="${escapeHtml(n.notificationId || "")}" data-notif-unread="${isUnread ? "1" : "0"}" style="display:block; text-decoration:none; border-bottom:1px solid var(--cs-border-subtle); padding:7px 4px; border-radius:4px; ${isUnread ? 'font-weight:600; background:var(--cs-surface-subtle);' : ''}">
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

  await updateUnreadBadge();
  scheduleNextPoll();

  if (!trigger.dataset.popoverBound) {
    trigger.dataset.popoverBound = "true";
    trigger.addEventListener("click", () => {
      renderPopover();
    });
  }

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
window.ensureSharedNavigation = ensureSharedNavigation;
