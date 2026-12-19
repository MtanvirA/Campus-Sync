function renderSchedule(container, entries) {
  if (!container) return;

  container.innerHTML = entries.map((entry) => {
    const status = entry.status || "Confirmed";
    const statusClass = status === "Confirmed" ? "success" : status === "Declined" ? "danger" : status === "Released" ? "info" : "warning";
    return `
      <article class="schedule-entry" style="padding:12px; border:1px solid var(--color-border); border-radius:var(--radius-card); background:var(--color-surface); margin-bottom:8px;">
        <div style="display:flex; justify-content:space-between; align-items:center;">
          <strong>${entry.courseName || entry.course}</strong>
          <span class="status-badge ${statusClass}">${status}</span>
        </div>
        <div style="margin-top:4px; font-size:12px; color:var(--color-text-secondary);">
          <span>${entry.courseId || ""} &middot; ${entry.day} ${entry.time || `${entry.startTime} - ${entry.endTime}`}</span>
          <span style="margin-left:8px; font-weight:600;">${entry.room}</span>
        </div>
        <small style="color:var(--color-text-muted); font-size:11px;">${entry.lecturerIdentifier || "Faculty assigned"}</small>
      </article>
    `;
  }).join("");
}

window.CampusSyncSchedule = { renderSchedule };

