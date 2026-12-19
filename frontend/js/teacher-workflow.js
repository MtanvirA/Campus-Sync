// ============================================================================
// Campus Sync - Teacher Workflow Controller (Real Backend Integration)
// Connects Teacher UI to ASP.NET Core Backend:
// - confirmations.html (Dynamic Confirmation, 9 PM Deadline, Cutoff)
// - reservations.html (Released Slot Inventory, FCFS Reservations, Conflicts)
// - dashboard.html (Live KPIs, Schedules, Confirmations)
// - schedule.html (Master Weekly Routine & Approved Extra Classes)
// - notifications.html (Live Notification Feed & Mark as Read)
// ============================================================================

document.addEventListener("DOMContentLoaded", async () => {
  // Enforce Teacher role requirement
  if (window.Auth && window.Auth.requireRole) {
    const isTeacher = await window.Auth.requireRole("Teacher");
    if (!isTeacher) return;
  }

  // Initialize active page components
  initDeadlineCountdown();
  initConfirmationsView();
  initReservationsView();
  initTeacherDashboardView();
  initTeacherScheduleView();
  initNotificationsView();
});

function notify(message, isError = false) {
  if (window.UiUtils && window.UiUtils.showToast) {
    window.UiUtils.showToast(message, isError);
  } else if (typeof showToast === "function") {
    showToast(message, isError);
  } else {
    alert(message);
  }
}

// ============================================================================
// 1. COUNTDOWN & 9:00 PM CUTOFF CONTROLLER (Authoritative Backend)
// ============================================================================

let countdownInterval = null;

async function initDeadlineCountdown() {
  const countdownEl = document.querySelector("[data-countdown-display]");
  const dashCountdownEl = document.querySelector("[data-dashboard-countdown]");
  const cutoffBtn = document.querySelector("[data-toggle-cutoff]");
  const cutoffBadge = document.querySelector("[data-cutoff-badge]");

  if (!countdownEl && !dashCountdownEl) return;

  async function update() {
    try {
      const deadline = await window.TeacherApi.getDeadlineStatus();
      if (!deadline) return;

      const isPassed = deadline.isPassed ?? deadline.isPastDeadline ?? false;
      let text = "";
      if (isPassed) {
        text = "Confirmation Closed (9:00 PM passed)";
      } else {
        const remaining = deadline.formattedCountdown || deadline.timeRemaining || "";
        text = remaining ? `${remaining} remaining` : "Deadline active";
      }

      if (countdownEl) {
        countdownEl.textContent = text;
        countdownEl.style.color = isPassed ? "var(--color-danger)" : "var(--color-warning)";
      }
      if (dashCountdownEl) {
        dashCountdownEl.textContent = text;
        dashCountdownEl.style.color = isPassed ? "var(--color-danger)" : "var(--color-warning)";
      }
      if (cutoffBadge) {
        cutoffBadge.style.display = isPassed ? "inline-flex" : "none";
        cutoffBadge.textContent = isPassed ? "Closed" : "Active";
      }
      if (cutoffBtn) {
        cutoffBtn.style.display = "none"; // Simulated manual cutoff button hidden in real backend mode
      }
    } catch (err) {
      console.warn("Could not fetch deadline status:", err);
      const errText = "Unable to verify cutoff status (API error)";
      if (countdownEl) {
        countdownEl.textContent = errText;
        countdownEl.style.color = "var(--color-danger)";
      }
      if (dashCountdownEl) {
        dashCountdownEl.textContent = errText;
        dashCountdownEl.style.color = "var(--color-danger)";
      }
    }
  }

  await update();
  if (countdownInterval) clearInterval(countdownInterval);
  countdownInterval = setInterval(update, 15000);
}

// ============================================================================
// 2. TEACHER CONFIRMATIONS PAGE (confirmations.html)
// ============================================================================

async function initConfirmationsView() {
  const container = document.querySelector("[data-confirmation-body]");
  if (!container) return;

  container.innerHTML = `<tr><td colspan="6"><div style="padding:24px; text-align:center;"><div class="spinner" style="margin:0 auto 8px;"></div><p style="color:var(--color-text-muted); font-size:13px;">Loading next teaching day schedules...</p></div></td></tr>`;

  try {
    const data = await window.TeacherApi.getNextTeachingDay();
    if (!data) {
      container.innerHTML = `<tr><td colspan="6"><div class="empty-state" style="padding:24px; text-align:center; color:var(--color-text-muted);">No schedule data returned from server.</div></td></tr>`;
      return;
    }

    const nextTeachingDate = data.nextTeachingDate || data.targetDate || "";
    const nextTeachingDayName = data.nextTeachingDayName || data.targetDay || "";
    const isDeadlinePassed = data.deadlineStatus?.isPassed ?? false;

    const todaySpan = document.querySelector("[data-context-today]");
    const tomorrowSpan = document.querySelector("[data-context-tomorrow]");
    const assignmentLabel = document.querySelector("[data-assignment-label]");

    if (todaySpan) todaySpan.textContent = data.todayDayName ? `${data.todayDayName}, ${data.todayDate}` : "Today";
    if (tomorrowSpan) tomorrowSpan.textContent = `${nextTeachingDayName}, ${nextTeachingDate}`;
    if (assignmentLabel) {
      assignmentLabel.textContent = `${data.teacherName} · Next Teaching Day: ${nextTeachingDate}`;
    }

    const classesList = data.classes || data.schedules || [];
    const total = data.totalClasses ?? data.totalClassesCount ?? classesList.length;
    const pending = data.pendingCount || 0;
    const confirmed = data.confirmedCount || 0;
    const declined = (data.declinedCount || 0) + (data.autoReleasedCount || 0);

    const countTotalEl = document.querySelector("[data-count-total]");
    const countPendingEl = document.querySelector("[data-count-pending]");
    const countConfirmedEl = document.querySelector("[data-count-confirmed]");
    const countDeclinedEl = document.querySelector("[data-count-declined]");

    if (countTotalEl) countTotalEl.textContent = String(total).padStart(2, "0");
    if (countPendingEl) countPendingEl.textContent = String(pending).padStart(2, "0");
    if (countConfirmedEl) countConfirmedEl.textContent = String(confirmed).padStart(2, "0");
    if (countDeclinedEl) countDeclinedEl.textContent = String(declined).padStart(2, "0");

    const allDoneBanner = document.querySelector("[data-confirmations-all-done]");
    if (allDoneBanner) allDoneBanner.hidden = !(total > 0 && pending === 0);

    if (!classesList.length) {
      container.innerHTML = `<tr><td colspan="6"><div class="empty-state" style="padding:24px; text-align:center; color:var(--color-text-muted);">No classes scheduled for next teaching day (${nextTeachingDayName}, ${nextTeachingDate}).</div></td></tr>`;
      return;
    }

    container.innerHTML = classesList.map(entry => {
      const status = entry.confirmationStatus || entry.status || "Pending";
      const isPastDeadline = entry.isPastDeadline ?? isDeadlinePassed;
      const canAct = status === "Pending" && !isPastDeadline;

      const statusBadgeHtml = renderStateBadge(entry);

      let actionCell = "";
      if (canAct) {
        actionCell = `
          <div style="display:flex; justify-content:flex-end; gap:6px;">
            <button class="button" data-action-confirm="${entry.scheduleId}" data-date="${entry.classDate || nextTeachingDate}">Confirm</button>
            <button class="button secondary-button" data-action-decline="${entry.scheduleId}" data-date="${entry.classDate || nextTeachingDate}">Decline</button>
          </div>
        `;
      } else {
        let reason = "Decision saved";
        if (status === "Confirmed") {
          reason = "Confirmed";
        } else if (status === "Declined") {
          reason = "Declined by teacher";
        } else if (status === "AutoReleased" || status === "Released") {
          reason = "Released at 9:00 PM cutoff";
        } else if (status === "Pending" && isPastDeadline) {
          reason = "Closed (9:00 PM cutoff passed)";
        }
        actionCell = `<span class="text-muted" style="font-size:11px;">${reason}</span>`;
      }

      const shortTime = (t) => (t ? String(t).slice(0, 5) : "");
      const displayTime = escapeHtml(entry.slotLabel || entry.formattedTime || (entry.startTime && entry.endTime ? `${shortTime(entry.startTime)} - ${shortTime(entry.endTime)}` : ""));
      const displayDate = escapeHtml(entry.classDate || nextTeachingDate);
      const displayDay = escapeHtml(entry.dayName || nextTeachingDayName);

      return `
        <tr data-schedule-id="${escapeHtml(entry.scheduleId)}">
          <td>
            <strong>${escapeHtml(entry.courseCode)}</strong>
            <span class="course-code">${escapeHtml(entry.courseTitle)} · Section ${escapeHtml(entry.sectionName)}</span>
          </td>
          <td>${displayDate}<br><small class="text-muted">${displayDay}</small></td>
          <td class="schedule-time">${displayTime}</td>
          <td><strong class="schedule-time">${escapeHtml(entry.building)} ${escapeHtml(entry.roomNumber)}</strong></td>
          <td>${statusBadgeHtml}</td>
          <td style="text-align: right">${actionCell}</td>
        </tr>
      `;
    }).join("");

    // Attach Confirm button handlers with double-click guard
    container.querySelectorAll("[data-action-confirm]").forEach(btn => {
      btn.addEventListener("click", async () => {
        const scheduleId = btn.dataset.actionConfirm;
        const classDate = btn.dataset.date;
        btn.disabled = true;
        btn.textContent = "Confirming...";

        try {
          const res = await window.TeacherApi.confirmClass(scheduleId, classDate);
          notify(res.message || "Class confirmed for next teaching day.");
          await initConfirmationsView();
        } catch (err) {
          notify(err.message || "Could not confirm class.", true);
          if (err.status === 409 || err.status === 400) {
            await initConfirmationsView();
            return;
          }
          btn.disabled = false;
          btn.textContent = "Confirm";
        }
      });
    });

    // Attach Decline button handlers
    container.querySelectorAll("[data-action-decline]").forEach(btn => {
      btn.addEventListener("click", () => {
        const scheduleId = btn.dataset.actionDecline;
        const classDate = btn.dataset.date;
        openDeclineModal(scheduleId, classDate);
      });
    });
  } catch (err) {
    container.innerHTML = `<tr><td colspan="6"><div class="empty-state" style="padding:24px; text-align:center; color:var(--color-danger);"><p style="margin-bottom:10px;">Error loading confirmations: ${escapeHtml(err.message || "Temporary failure")}</p><button class="button secondary-button" type="button" data-retry-confirmations>Retry</button></div></td></tr>`;
    container.querySelector("[data-retry-confirmations]")?.addEventListener("click", () => initConfirmationsView());
  }
}

function openDeclineModal(scheduleId, classDate) {
  let modal = document.querySelector("#teacher-decline-dialog");
  if (!modal) {
    modal = document.createElement("dialog");
    modal.id = "teacher-decline-dialog";
    modal.className = "modern-dialog";
    document.body.appendChild(modal);
  }

  modal.innerHTML = `
    <h2>Decline and release class slot?</h2>
    <p>Declining will mark this class cancelled for next teaching day. Its timeslot and classroom/laboratory will immediately become available in the released slot inventory for eligible faculty (BR-01, BR-03).</p>
    <div style="margin: 12px 0;">
      <label for="decline-remarks" style="display:block; font-size:12px; margin-bottom:4px; font-weight:600;">Remarks (Optional):</label>
      <input type="text" id="decline-remarks" placeholder="Reason for cancellation" style="width:100%; padding:8px; border:1px solid var(--color-border); border-radius:4px; font-size:13px;">
    </div>
    <div class="dialog-actions">
      <button class="button secondary-button" data-modal-cancel>Keep class</button>
      <button class="button button-danger" data-modal-confirm>Yes, decline &amp; release</button>
    </div>
  `;

  modal.showModal();

  modal.querySelector("[data-modal-cancel]").onclick = () => modal.close();
  const confirmBtn = modal.querySelector("[data-modal-confirm]");
  confirmBtn.onclick = async () => {
    confirmBtn.disabled = true;
    confirmBtn.textContent = "Releasing...";
    const remarks = modal.querySelector("#decline-remarks")?.value || "";

    try {
      const res = await window.TeacherApi.declineClass(scheduleId, classDate, remarks);
      modal.close();
      notify(res.message || "Class declined. Timeslot and room released to department inventory.");
      await initConfirmationsView();
    } catch (err) {
      notify(err.message || "Could not decline class.", true);
      confirmBtn.disabled = false;
      confirmBtn.textContent = "Yes, decline & release";
    }
  };
}

// ============================================================================
// 3. RELEASED SLOTS & RESERVATION PAGE (reservations.html)
// ============================================================================

// ----------------------------------------------------------------------------
// 7-State Timetable Visual Vocabulary (Colour + Border + Inline SVG + Text)
// ----------------------------------------------------------------------------
const TIMETABLE_STATES = {
  scheduled: { key: "scheduled", label: "Scheduled", css: "tt-state-scheduled" },
  pending: { key: "pending", label: "Pending", css: "tt-state-pending" },
  confirmed: { key: "confirmed", label: "Confirmed", css: "tt-state-confirmed" },
  declined: { key: "declined", label: "Declined", css: "tt-state-declined" },
  released: { key: "released", label: "Auto-Released", css: "tt-state-released" },
  reserved: { key: "reserved", label: "Reserved", css: "tt-state-reserved" },
  makeup: { key: "makeup", label: "Makeup Class", css: "tt-state-makeup" }
};

function getTimetableStateIcon(key) {
  const attrs = 'viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"';
  const icons = {
    scheduled: '<rect x="2.5" y="3" width="11" height="10.5" rx="1.5"/><path d="M2.5 6.5h11"/>',
    pending: '<circle cx="8" cy="8" r="5.5"/><path d="M8 5v3.2l2 1.2"/>',
    confirmed: '<circle cx="8" cy="8" r="5.5"/><path d="M5.5 8.1l1.7 1.7 3.3-3.5"/>',
    declined: '<circle cx="8" cy="8" r="5.5"/><path d="M6 6l4 4M10 6l-4 4"/>',
    released: '<rect x="3.5" y="7" width="9" height="6.5" rx="1.2"/><path d="M5.5 7V5a2.5 2.5 0 0 1 4.6-1.3"/>',
    reserved: '<path d="M4.5 2.5h7a1 1 0 0 1 1 1v10L8 10.7l-4.5 2.8v-10a1 1 0 0 1 1-1z"/>',
    makeup: '<rect x="2.5" y="2.5" width="11" height="11" rx="1.5"/><path d="M8 5.2v5.6M5.2 8h5.6"/>'
  };
  return `<svg ${attrs}>${icons[key] || icons.scheduled}</svg>`;
}

function resolveTimetableState(entry) {
  if (!entry) return TIMETABLE_STATES.scheduled;
  const raw = String(entry.confirmationStatus || entry.status || "").trim();
  const remarks = String(entry.remarks || "").toLowerCase();
  if (entry.isExtra || remarks.includes("makeup") || remarks.includes("extra class")) {
    return raw === "Reserved" && !remarks.includes("makeup") ? TIMETABLE_STATES.reserved : TIMETABLE_STATES.makeup;
  }
  switch (raw) {
    case "Confirmed": return TIMETABLE_STATES.confirmed;
    case "Pending": return TIMETABLE_STATES.pending;
    case "Declined": return TIMETABLE_STATES.declined;
    case "AutoReleased":
    case "Released": return TIMETABLE_STATES.released;
    case "Reserved": return TIMETABLE_STATES.reserved;
    case "Makeup":
    case "Makeup Class": return TIMETABLE_STATES.makeup;
    default: return TIMETABLE_STATES.scheduled;
  }
}

function renderStateBadge(entry) {
  const st = resolveTimetableState(entry);
  return `<span class="tt-state-badge ${st.css}">${getTimetableStateIcon(st.key)}<span>${escapeHtml(st.label)}</span></span>`;
}

function renderTimetableLegend(container) {
  if (!container) return;
  container.innerHTML = Object.values(TIMETABLE_STATES).map(st =>
    `<span class="tt-legend-item ${st.css}">${getTimetableStateIcon(st.key)}<span>${escapeHtml(st.label)}</span></span>`
  ).join("");
}

function escapeHtml(str) {
  if (str === null || str === undefined) return "";
  return String(str)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

async function initReservationsView() {
  const container = document.querySelector("[data-reservation-body]");
  if (!container) return;

  container.innerHTML = `<tr><td colspan="7"><div style="padding:24px; text-align:center;"><div class="spinner" style="margin:0 auto 8px;"></div><p style="color:var(--color-text-muted); font-size:13px;">Loading released slot inventory...</p></div></td></tr>`;

  try {
    const [releasedSlots, myReservations, myCourses] = await Promise.all([
      window.TeacherApi.getReleasedSlots(),
      window.TeacherApi.getMyReservations(),
      window.TeacherApi.getMyCourses()
    ]);

    const filterSelect = document.querySelector("[data-inventory-filter]");
    const slots = Array.isArray(releasedSlots) ? releasedSlots : [];
    const myRes = Array.isArray(myReservations) ? myReservations : [];
    const courses = Array.isArray(myCourses) ? myCourses : [];

    function renderTable() {
      const filter = filterSelect ? filterSelect.value : "all";
      const activeMyRes = myRes
        .filter(r => r.reservationStatus === "Pending" || r.reservationStatus === "Reserved")
        .map(r => ({
          isMineReservation: true,
          reservationId: r.reservationId,
          scheduleId: r.originalScheduleId,
          classDate: r.classDate,
          dayName: r.classDate ? new Date(`${r.classDate}T00:00:00`).toLocaleDateString("en-US", { weekday: "long" }) : "",
          slotLabel: r.slotLabel || `${r.startTime} - ${r.endTime}`,
          startTime: r.startTime,
          endTime: r.endTime,
          building: r.building,
          roomNumber: r.roomNumber,
          originalSectionName: r.targetSectionName,
          originalCourseCode: r.targetCourseCode,
          originalCourseTitle: r.targetCourseTitle,
          reservationStatus: "Reserved"
        }));

      let list = [];
      if (filter === "available") {
        list = slots;
      } else if (filter === "reserved") {
        list = activeMyRes;
      } else {
        list = [...slots, ...activeMyRes];
      }

      if (!list.length) {
        container.innerHTML = `<tr><td colspan="7"><div class="empty-state" style="padding:24px; text-align:center; color:var(--color-text-muted);">No released slots matching criteria.</div></td></tr>`;
        return;
      }

      container.innerHTML = list.map(entry => {
        const isReserved = entry.isMineReservation || entry.reservationStatus === "Reserved";
        let statusBadge = `<span class="status-badge info">Available</span>`;
        let actionHtml = `<button class="button" data-quick-reserve="${escapeHtml(entry.scheduleId)}" data-date="${escapeHtml(entry.classDate)}">Reserve</button>`;

        if (isReserved) {
          statusBadge = `<span class="status-badge success">Reserved (You)</span>`;
          actionHtml = `<button class="button secondary-button" style="padding:4px 8px; font-size:11px;" data-cancel-reservation="${escapeHtml(entry.reservationId)}">Cancel</button>`;
        }

        const safeDate = escapeHtml(entry.classDate);
        const safeDay = escapeHtml(entry.dayName);
        const safeTime = escapeHtml(entry.slotLabel || `${entry.startTime} - ${entry.endTime}`);
        const safeRoom = `${escapeHtml(entry.building)} ${escapeHtml(entry.roomNumber)}`;
        const safeSection = escapeHtml(entry.originalSectionName);
        const safeCode = escapeHtml(entry.originalCourseCode);
        const safeTitle = escapeHtml(entry.originalCourseTitle);

        return `
          <tr>
            <td><strong>${safeDate}</strong><br><small class="text-muted">${safeDay}</small></td>
            <td class="schedule-time">${safeTime}</td>
            <td><strong>${safeRoom}</strong></td>
            <td>Section ${safeSection}</td>
            <td><strong>${safeCode}</strong><span class="course-code">${safeTitle}</span></td>
            <td>${statusBadge}</td>
            <td style="text-align: right">${actionHtml}</td>
          </tr>
        `;
      }).join("");

      // Quick reserve button handlers
      container.querySelectorAll("[data-quick-reserve]").forEach(btn => {
        btn.addEventListener("click", () => {
          const scheduleId = btn.dataset.quickReserve;
          const slot = slots.find(s => String(s.scheduleId) === String(scheduleId));
          openReservationModal(slot, courses);
        });
      });

      // Cancel reservation handlers
      container.querySelectorAll("[data-cancel-reservation]").forEach(btn => {
        btn.addEventListener("click", async () => {
          const resId = btn.dataset.cancelReservation;
          if (!confirm("Are you sure you want to cancel this reservation? The slot will return to available inventory.")) return;
          btn.disabled = true;
          btn.textContent = "Canceling...";
          try {
            await window.TeacherApi.cancelReservation(resId);
            notify("Reservation cancelled. The slot is available again.");
            await initReservationsView();
          } catch (err) {
            notify(err.message || "Failed to cancel reservation.", true);
            btn.disabled = false;
            btn.textContent = "Cancel";
          }
        });
      });
    }

    if (filterSelect) {
      filterSelect.onchange = renderTable;
    }

    renderTable();
    initCascadingReservationBuilder(slots, courses);
  } catch (err) {
    container.innerHTML = `<tr><td colspan="7"><div class="empty-state" style="padding:24px; text-align:center; color:var(--color-danger);">Error loading released slots: ${escapeHtml(err.message)}</div></td></tr>`;
  }
}

function showConflictBanner(message) {
  const banner = document.querySelector("#reservation-conflict-banner");
  const msg = document.querySelector("#reservation-conflict-message");
  if (banner && msg) {
    msg.innerHTML = `<strong>Conflict detected (BR-05 / BR-06):</strong> ${escapeHtml(message)}`;
    banner.style.display = "flex";
    banner.scrollIntoView({ behavior: "smooth", block: "nearest" });
  } else {
    notify(message, true);
  }
}

function openReservationModal(slot, courses, preselectedOfferingId = null) {
  if (!slot) return;

  let modal = document.querySelector("#teacher-reserve-dialog");
  if (!modal) {
    modal = document.createElement("dialog");
    modal.id = "teacher-reserve-dialog";
    modal.className = "modern-dialog";
    document.body.appendChild(modal);
  }

  const courseList = Array.isArray(courses) ? courses : [];
  const courseOptions = courseList.map(c => {
    const isSelected = preselectedOfferingId && String(c.offeringId) === String(preselectedOfferingId) ? " selected" : "";
    return `<option value="${escapeHtml(c.offeringId)}"${isSelected}>${escapeHtml(c.courseCode)} - ${escapeHtml(c.courseTitle)} (Section ${escapeHtml(c.sectionName)})</option>`;
  }).join("");

  const safeDate = escapeHtml(slot.classDate);
  const safeDay = escapeHtml(slot.dayName);
  const safeTime = escapeHtml(slot.slotLabel || `${slot.startTime} - ${slot.endTime}`);
  const safeRoom = `${escapeHtml(slot.building)} ${escapeHtml(slot.roomNumber)}`;

  modal.innerHTML = `
    <h2>Reserve Released Slot</h2>
    <p style="margin:4px 0 12px; color:var(--color-text-secondary); font-size:13px;">
      Selected Room: <strong>${safeRoom}</strong>
    </p>
    <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px; margin: 12px 0;">
      <label for="reserve-modal-date" style="font-size:12px; font-weight:600;">
        Reservation Date:
        <div style="position:relative; display:flex; align-items:center; margin-top:4px;">
          <input type="date" id="reserve-modal-date" value="${safeDate}" readonly style="width:100%; padding:8px 30px 8px 8px; border:1px solid var(--color-border); border-radius:4px; font-size:13px; background:#f8fafc;">
          <button type="button" class="picker-trigger-btn" data-trigger-modal-date aria-label="Open calendar" title="Open calendar" style="position:absolute; right:6px; background:none; border:none; cursor:pointer; font-size:13px; padding:2px;">📅</button>
        </div>
      </label>
      <label for="reserve-modal-time" style="font-size:12px; font-weight:600;">
        Time Window:
        <div style="position:relative; display:flex; align-items:center; margin-top:4px;">
          <input type="time" id="reserve-modal-time" value="${slot.startTime ? slot.startTime.substring(0, 5) : '09:00'}" readonly style="width:100%; padding:8px 30px 8px 8px; border:1px solid var(--color-border); border-radius:4px; font-size:13px; background:#f8fafc;">
          <button type="button" class="picker-trigger-btn" data-trigger-modal-time aria-label="Open clock" title="Open clock" style="position:absolute; right:6px; background:none; border:none; cursor:pointer; font-size:13px; padding:2px;">⏰</button>
        </div>
      </label>
    </div>
    <div style="margin: 12px 0;">
      <label for="reserve-offering-select" style="display:block; font-size:12px; margin-bottom:4px; font-weight:600;">For Course Offering:</label>
      <select id="reserve-offering-select" style="width:100%; padding:8px; border:1px solid var(--color-border); border-radius:4px; font-size:13px;">
        ${courseOptions.length ? courseOptions : '<option value="">No active course offerings assigned to you</option>'}
      </select>
    </div>
    <div style="margin: 12px 0;">
      <label for="reserve-purpose" style="display:block; font-size:12px; margin-bottom:4px; font-weight:600;">Purpose / Remarks:</label>
      <input type="text" id="reserve-purpose" value="Makeup / Extra session" style="width:100%; padding:8px; border:1px solid var(--color-border); border-radius:4px; font-size:13px;">
    </div>
    <div id="reserve-modal-error" style="display:none; color:var(--color-danger); font-size:12px; margin-bottom:10px;"></div>
    <div class="dialog-actions">
      <button class="button secondary-button" data-modal-cancel>Cancel</button>
      <button class="button" data-modal-confirm>Confirm Reservation (FCFS)</button>
    </div>
  `;

  modal.showModal();

  const modalDate = modal.querySelector("#reserve-modal-date");
  const modalTime = modal.querySelector("#reserve-modal-time");
  modal.querySelector("[data-trigger-modal-date]")?.addEventListener("click", () => {
    try { modalDate?.showPicker(); } catch { modalDate?.focus(); }
  });
  modal.querySelector("[data-trigger-modal-time]")?.addEventListener("click", () => {
    try { modalTime?.showPicker(); } catch { modalTime?.focus(); }
  });

  modal.querySelector("[data-modal-cancel]").onclick = () => modal.close();
  const confirmBtn = modal.querySelector("[data-modal-confirm]");
  const errBox = modal.querySelector("#reserve-modal-error");

  confirmBtn.onclick = async () => {
    const offeringId = modal.querySelector("#reserve-offering-select")?.value;
    const purpose = modal.querySelector("#reserve-purpose")?.value || "Makeup session";

    if (!offeringId) {
      errBox.textContent = "Please select an assigned course offering.";
      errBox.style.display = "block";
      return;
    }

    confirmBtn.disabled = true;
    confirmBtn.textContent = "Reserving...";
    errBox.style.display = "none";

    try {
      const res = await window.TeacherApi.createReservation(
        slot.scheduleId,
        slot.classDate,
        offeringId,
        purpose,
        slot.roomId
      );

      modal.close();
      notify(res.message || "Slot reserved successfully! (First-Come, First-Served applied)");
      const banner = document.querySelector("#reservation-conflict-banner");
      if (banner) banner.style.display = "none";
      await initReservationsView();
    } catch (err) {
      confirmBtn.disabled = false;
      confirmBtn.textContent = "Confirm Reservation (FCFS)";
      errBox.textContent = err.message || "Reservation conflict detected.";
      errBox.style.display = "block";
      showConflictBanner(err.message);
    }
  };
}

function initCascadingReservationBuilder(slots, courses) {
  const dateInput = document.querySelector("[data-reservation-date]");
  const datePickerBtn = document.querySelector("[data-trigger-date-picker]");
  const timeSelect = document.querySelector("[data-reservation-time]");
  const roomSelect = document.querySelector("[data-reservation-room]");
  const semesterSelect = document.querySelector("[data-reservation-semester]");
  const courseSelect = document.querySelector("[data-reservation-course]");
  const reserveButton = document.querySelector("[data-reserve-selected]");
  const preview = document.querySelector("[data-reservation-preview]");

  if (!timeSelect || !roomSelect || !semesterSelect || !courseSelect || !reserveButton) return;

  const option = (value, label) => `<option value="${escapeHtml(value)}">${escapeHtml(label)}</option>`;
  const timeKey = (entry) => `${entry.classDate}|${entry.startTime}-${entry.endTime}`;
  const timeLabel = (entry) => `${entry.classDate} (${entry.dayName}) · ${entry.slotLabel || `${entry.startTime}-${entry.endTime}`}`;

  // Only offer available released slots for new reservations
  let availableSlots = (slots || []).filter(s => s.reservationStatus === "Available");

  if (dateInput) {
    const todayStr = new Date().toISOString().split("T")[0];
    dateInput.min = todayStr;
    const availableDates = [...new Set(availableSlots.map(e => e.classDate))].sort();
    if (!dateInput.value && availableDates.length) {
      dateInput.value = availableDates[0];
    }
  }

  if (datePickerBtn && dateInput) {
    datePickerBtn.onclick = () => {
      try {
        if (typeof dateInput.showPicker === "function") {
          dateInput.showPicker();
        } else {
          dateInput.focus();
        }
      } catch {
        dateInput.focus();
      }
    };
  }

  function populateTimeSlots(filterDate = null) {
    const targetSlots = filterDate
      ? availableSlots.filter(s => s.classDate === filterDate)
      : availableSlots;

    timeSelect.innerHTML = `<option value="">Select an available slot</option>`;
    if (!targetSlots.length) {
      timeSelect.innerHTML = filterDate
        ? `<option value="">No released slots on ${escapeHtml(filterDate)}</option>`
        : `<option value="">No released slots available</option>`;
      return;
    }

    [...new Map(targetSlots.map(e => [timeKey(e), e])).values()].forEach(e => {
      timeSelect.insertAdjacentHTML("beforeend", option(timeKey(e), timeLabel(e)));
    });

    if (targetSlots.length === 1) {
      timeSelect.value = timeKey(targetSlots[0]);
    }
  }

  populateTimeSlots(dateInput ? dateInput.value : null);

  function reset(select, placeholder) {
    select.innerHTML = `<option value="">${escapeHtml(placeholder)}</option>`;
    select.disabled = true;
  }

  function getSemesterKey(course) {
    if (course.semesterName) return course.semesterName;
    if (course.semesterId) return `Semester ${course.semesterId}`;
    if (course.semesterNumber) return `Semester ${course.semesterNumber}`;
    return "Assigned Semester";
  }

  function refresh() {
    const selectedTime = timeSelect.value;
    const selectedRoom = roomSelect.value;
    const selectedSemester = semesterSelect.value;
    const selectedOfferingId = courseSelect.value;

    reset(roomSelect, "Select a room or lab");
    reset(semesterSelect, "Select a semester");
    reset(courseSelect, "Select a target course");
    reserveButton.disabled = true;
    preview.textContent = "Choose a date and time slot to begin.";

    // 1. Validate Time Selection
    if (!selectedTime) {
      if (dateInput && dateInput.value) {
        const slotsForDate = availableSlots.filter(e => e.classDate === dateInput.value);
        if (!slotsForDate.length) {
          preview.textContent = `No released slots available on ${dateInput.value}. Please choose another date or inspect the inventory below.`;
        }
      }
      return;
    }

    const matchingTimeSlots = availableSlots.filter(e => timeKey(e) === selectedTime);
    if (!matchingTimeSlots.length) return;

    // Sync dateInput if mismatched
    if (dateInput && dateInput.value !== matchingTimeSlots[0].classDate) {
      dateInput.value = matchingTimeSlots[0].classDate;
    }

    // 2. Populate Rooms
    const roomKeys = [...new Set(matchingTimeSlots.map(e => String(e.roomId)))];
    roomKeys.forEach(rId => {
      const slotItem = matchingTimeSlots.find(e => String(e.roomId) === rId);
      roomSelect.insertAdjacentHTML("beforeend", option(rId, `${slotItem.building} ${slotItem.roomNumber} (${slotItem.roomType || "Room"})`));
    });
    roomSelect.disabled = false;
    if (selectedRoom && roomKeys.includes(selectedRoom)) roomSelect.value = selectedRoom;
    if (!roomSelect.value) return;

    const chosenSlot = matchingTimeSlots.find(e => String(e.roomId) === roomSelect.value);
    if (!chosenSlot) return;

    // 3. Populate Semesters from teacher's eligible course offerings
    const teacherCourses = Array.isArray(courses) ? courses : [];
    if (!teacherCourses.length) {
      preview.textContent = "No active course offerings assigned to you.";
      return;
    }

    const semesterNames = [...new Set(teacherCourses.map(c => getSemesterKey(c)))];
    semesterNames.forEach(sem => semesterSelect.insertAdjacentHTML("beforeend", option(sem, sem)));
    semesterSelect.disabled = false;
    if (selectedSemester && semesterNames.includes(selectedSemester)) semesterSelect.value = selectedSemester;
    if (!semesterSelect.value) return;

    // 4. Populate Target Course Offerings assigned to teacher for selected semester
    const eligibleOfferings = teacherCourses.filter(c => getSemesterKey(c) === semesterSelect.value);
    eligibleOfferings.forEach(c => {
      courseSelect.insertAdjacentHTML("beforeend", option(c.offeringId, `${c.courseCode} · ${c.courseTitle} (Section ${c.sectionName})`));
    });
    courseSelect.disabled = false;
    if (selectedOfferingId && eligibleOfferings.some(c => String(c.offeringId) === String(selectedOfferingId))) {
      courseSelect.value = selectedOfferingId;
    }
    if (!courseSelect.value) return;

    const chosenOffering = eligibleOfferings.find(c => String(c.offeringId) === String(courseSelect.value));
    if (chosenOffering) {
      const safeTimeDisplay = escapeHtml(chosenSlot.slotLabel || `${chosenSlot.startTime}-${chosenSlot.endTime}`);
      preview.innerHTML = `<strong>Ready to reserve:</strong> ${escapeHtml(chosenSlot.classDate)} · ${safeTimeDisplay} · <strong>${escapeHtml(chosenSlot.building)} ${escapeHtml(chosenSlot.roomNumber)}</strong> &rarr; <strong>${escapeHtml(chosenOffering.courseCode)}</strong> (Section ${escapeHtml(chosenOffering.sectionName)})`;
      reserveButton.disabled = false;
      reserveButton.onclick = () => openReservationModal(chosenSlot, teacherCourses, chosenOffering.offeringId);
    }
  }

  if (dateInput) {
    dateInput.onchange = async () => {
      try {
        const freshSlots = await window.TeacherApi.getReleasedSlots(dateInput.value || null);
        availableSlots = (Array.isArray(freshSlots) ? freshSlots : []).filter(s => s.reservationStatus === "Available");
      } catch (err) {
        notify(err.message || "Failed to refresh released slots for selected date.", true);
      }
      populateTimeSlots(dateInput.value);
      refresh();
    };
  }

  [timeSelect, roomSelect, semesterSelect, courseSelect].forEach(select => {
    select.onchange = refresh;
  });

  refresh();
}

// ============================================================================
// 4. TEACHER DASHBOARD VIEW (dashboard.html)
// ============================================================================

async function initTeacherDashboardView() {
  const container = document.querySelector("[data-dashboard-tomorrow-body]");
  if (!container) return;

  container.innerHTML = `<tr><td colspan="5"><div style="padding:16px; text-align:center;"><div class="spinner" style="margin:0 auto 8px;"></div><p style="color:var(--color-text-muted); font-size:12px;">Loading schedule summary...</p></div></td></tr>`;

  try {
    const data = await window.TeacherApi.getDashboard();
    if (!data) return;

    const greetingEl = document.querySelector("[data-greeting-name]");
    if (greetingEl) {
      greetingEl.textContent = data.fullName || "Faculty Member";
    }

    const tomorrowLabel = document.querySelector("[data-dashboard-tomorrow-label]");
    if (tomorrowLabel) {
      tomorrowLabel.textContent = `${data.nextTeachingDayName || "Next teaching day"}, ${data.nextTeachingDayDate || ""}`;
    }

    const tomorrowClasses = data.nextTeachingDayClasses || [];
    const total = tomorrowClasses.length;
    const pending = data.pendingConfirmationsCount || 0;
    const confirmed = data.confirmedClassesCount || 0;
    const released = data.availableReleasedSlotsCount || 0;

    const allConfirmedBanner = document.querySelector("[data-dashboard-all-confirmed]");
    if (allConfirmedBanner) allConfirmedBanner.hidden = !(total > 0 && pending === 0);

    const totalEl = document.querySelector("[data-dash-tomorrow-count]");
    const pendingEl = document.querySelector("[data-dash-pending-count]");
    const confirmedEl = document.querySelector("[data-dash-confirmed-count]");
    const releasedEl = document.querySelector("[data-dash-released-count]");

    if (totalEl) totalEl.textContent = String(total).padStart(2, "0");
    if (pendingEl) pendingEl.textContent = String(pending).padStart(2, "0");
    if (confirmedEl) confirmedEl.textContent = String(confirmed).padStart(2, "0");
    if (releasedEl) releasedEl.textContent = String(released).padStart(2, "0");

    const notifBadge = document.querySelector("[data-notification-count]");
    if (notifBadge && typeof data.unreadNotificationsCount === "number") {
      notifBadge.textContent = String(data.unreadNotificationsCount);
    }

    if (!tomorrowClasses.length) {
      container.innerHTML = `<tr><td colspan="5"><div style="padding:16px; text-align:center; color:var(--color-text-muted);">No classes scheduled for tomorrow (${data.nextTeachingDayDate}).</div></td></tr>`;
      return;
    }

    container.innerHTML = tomorrowClasses.map(entry => {
      const badgeHtml = renderStateBadge(entry);
      let actionBtn = "";

      if (entry.status === "Pending") {
        actionBtn = `
          <div style="display:flex; justify-content:flex-end; gap:6px;">
            <button class="button" data-dash-confirm="${entry.scheduleId}" data-date="${data.nextTeachingDayDate}">Confirm</button>
            <button class="button secondary-button" data-dash-decline="${entry.scheduleId}" data-date="${data.nextTeachingDayDate}">Decline</button>
          </div>
        `;
      } else {
        actionBtn = `<span class="text-muted" style="font-size:11px;">${escapeHtml(entry.status)}</span>`;
      }

      return `
        <tr>
          <td class="schedule-time">${escapeHtml(entry.slotLabel || entry.formattedTime || `${String(entry.startTime || "").slice(0, 5)} - ${String(entry.endTime || "").slice(0, 5)}`)}</td>
          <td><strong>${escapeHtml(entry.courseTitle)}</strong><span class="course-code">${escapeHtml(entry.courseCode)} · Section ${escapeHtml(entry.sectionName)}</span></td>
          <td>${escapeHtml(entry.building)} ${escapeHtml(entry.roomNumber)}</td>
          <td>${badgeHtml}</td>
          <td style="text-align: right">${actionBtn}</td>
        </tr>
      `;
    }).join("");

    container.querySelectorAll("[data-dash-confirm]").forEach(btn => {
      btn.addEventListener("click", async () => {
        const scheduleId = btn.dataset.dashConfirm;
        const date = btn.dataset.date;
        btn.disabled = true;
        btn.textContent = "Confirming...";

        try {
          const res = await window.TeacherApi.confirmClass(scheduleId, date);
          notify(res.message || "Class confirmed for tomorrow.");
          await initTeacherDashboardView();
        } catch (err) {
          notify(err.message || "Could not confirm class.", true);
          if (err.status === 409 || err.status === 400) {
            await initTeacherDashboardView();
            return;
          }
          btn.disabled = false;
          btn.textContent = "Confirm";
        }
      });
    });

    container.querySelectorAll("[data-dash-decline]").forEach(btn => {
      btn.addEventListener("click", () => {
        openDeclineModal(btn.dataset.dashDecline, btn.dataset.date);
      });
    });
  } catch (err) {
    container.innerHTML = `<tr><td colspan="5"><div style="padding:16px; text-align:center; color:var(--color-danger);">Error loading dashboard: ${err.message}</div></td></tr>`;
  }
}

// ============================================================================
// 5. TEACHER SCHEDULE VIEW (schedule.html)
// ============================================================================

async function initTeacherScheduleView() {
  const container = document.querySelector("[data-teacher-schedule-body]");
  const gridContainer = document.querySelector("[data-teacher-timetable-grid]");
  const agendaContainer = document.querySelector("[data-teacher-timetable-agenda]");
  const legendContainer = document.querySelector("[data-timetable-legend]");
  const listWrap = document.querySelector("[data-teacher-schedule-list]");
  const viewToggle = document.querySelector("[data-schedule-view-toggle]");
  if (!container && !gridContainer) return;

  renderTimetableLegend(legendContainer);

  const filterSelect = document.querySelector("[data-schedule-day-filter]");
  const selectedDay = filterSelect ? filterSelect.value : "all";
  const teachingDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday"];

  if (container) {
    container.innerHTML = `<tr><td colspan="7"><div style="padding:24px; text-align:center;"><div class="spinner" style="margin:0 auto 8px;"></div><p style="color:var(--cs-ink-muted); font-size:13px;">Loading teaching schedule routine...</p></div></td></tr>`;
  }

  // Bind desktop view mode toggle (Weekly grid vs Table list)
  if (viewToggle && !viewToggle.dataset.bound) {
    viewToggle.dataset.bound = "true";
    viewToggle.querySelectorAll("[data-view-mode]").forEach(btn => {
      btn.addEventListener("click", () => {
        const mode = btn.dataset.viewMode;
        viewToggle.querySelectorAll("[data-view-mode]").forEach(b => {
          const active = b.dataset.viewMode === mode;
          b.classList.toggle("is-active", active);
          b.setAttribute("aria-pressed", String(active));
        });
        if (gridContainer) gridContainer.classList.toggle("tt-hidden", mode !== "grid");
        if (listWrap) listWrap.classList.toggle("tt-hidden", mode !== "list");
      });
    });
  }

  try {
    const res = await window.TeacherApi.getMySchedule(selectedDay);
    const allEntries = res && res.data ? res.data : (Array.isArray(res) ? res : []);
    const summary = res && res.summary ? res.summary : {};

    const assignedCountEl = document.querySelector("[data-schedule-assigned-count]");
    const confirmedCountEl = document.querySelector("[data-schedule-confirmed-count]");
    const releasedCountEl = document.querySelector("[data-schedule-released-count]");
    const reservedCountEl = document.querySelector("[data-schedule-reserved-count]");

    if (assignedCountEl) assignedCountEl.textContent = String(summary.assignedCount ?? allEntries.length).padStart(2, "0");
    if (confirmedCountEl) confirmedCountEl.textContent = String(summary.confirmedCount ?? allEntries.filter(e => e.status === "Confirmed").length).padStart(2, "0");
    if (releasedCountEl) releasedCountEl.textContent = String(summary.releasedCount ?? allEntries.filter(e => e.status === "Declined" || e.status === "Released" || e.status === "AutoReleased").length).padStart(2, "0");
    if (reservedCountEl) reservedCountEl.textContent = String(summary.reservedCount ?? allEntries.filter(e => e.isExtra).length).padStart(2, "0");

    // 1. Render Table List View
    if (container) {
      if (!allEntries.length) {
        container.innerHTML = `<tr><td colspan="7"><div style="padding:20px; text-align:center; color:var(--cs-ink-muted);">No schedule entries for the selected filter.</div></td></tr>`;
      } else {
        const dayOrder = { Sunday: 1, Monday: 2, Tuesday: 3, Wednesday: 4, Thursday: 5, Friday: 6, Saturday: 7 };
        const sorted = [...allEntries].sort((a, b) => (dayOrder[a.day] || 99) - (dayOrder[b.day] || 99) || String(a.time || "").localeCompare(String(b.time || "")));
        container.innerHTML = sorted.map(e => `
          <tr>
            <td><strong>${escapeHtml(e.day)}</strong></td>
            <td class="schedule-time">${escapeHtml(e.time)}</td>
            <td><strong>${escapeHtml(e.courseId)}</strong><span class="course-code">${escapeHtml(e.courseName)}</span></td>
            <td><strong>${escapeHtml(e.room)}</strong></td>
            <td>${escapeHtml(e.semester ? `Batch/Sec ${e.semester}` : "—")}</td>
            <td>${renderStateBadge(e)}</td>
            <td style="text-align:right; font-size:11px;" class="text-muted">${escapeHtml(e.remarks || "")}</td>
          </tr>
        `).join("");
      }
    }

    // 2. Render Desktop 5-Day × Period Weekly Grid (derived strictly from returned records)
    if (gridContainer) {
      const uniquePeriods = [...new Set(allEntries.map(e => e.time).filter(Boolean))].sort((a, b) => String(a).localeCompare(String(b)));
      const visibleDays = selectedDay && selectedDay !== "all" ? [selectedDay] : teachingDays;

      if (!uniquePeriods.length) {
        gridContainer.innerHTML = `<div class="tt-agenda-empty" style="margin:12px;">No schedule entries found for the selected filter.</div>`;
      } else {
        const headerCells = `<th>Period</th>${visibleDays.map(d => `<th scope="col">${escapeHtml(d)}</th>`).join("")}`;
        const bodyRows = uniquePeriods.map(period => {
          const cells = visibleDays.map(day => {
            const matching = allEntries.filter(e => e.day === day && e.time === period);
            if (!matching.length) {
              return `<td><div class="tt-period-empty">—</div></td>`;
            }
            const blocks = matching.map(e => {
              const st = resolveTimetableState(e);
              return `
                <article class="tt-block ${st.css}">
                  <div class="tt-block-top">
                    <span class="tt-block-code">${escapeHtml(e.courseId || "")}</span>
                    <span class="tt-block-state">${getTimetableStateIcon(st.key)}<span>${escapeHtml(st.label)}</span></span>
                  </div>
                  <div class="tt-block-title" title="${escapeHtml(e.courseName || "")}">${escapeHtml(e.courseName || "")}</div>
                  <div class="tt-block-meta">${escapeHtml(e.room || "TBD")}${e.semester ? ` · ${escapeHtml(e.semester)}` : ""}</div>
                </article>
              `;
            }).join("");
            return `<td>${blocks}</td>`;
          }).join("");
          return `<tr><th scope="row" class="tt-period-cell">${escapeHtml(period)}</th>${cells}</tr>`;
        }).join("");

        gridContainer.innerHTML = `<table class="tt-desktop-grid"><thead><tr>${headerCells}</tr></thead><tbody>${bodyRows}</tbody></table>`;
      }
    }

    // 3. Render Mobile Day-Agenda with client-side Sun–Thu tabs
    if (agendaContainer) {
      let activeAgendaDay = selectedDay && selectedDay !== "all"
        ? selectedDay
        : (teachingDays.find(d => allEntries.some(e => e.day === d)) || teachingDays[0]);

      const renderAgenda = (day) => {
        activeAgendaDay = day;
        const dayEntries = allEntries
          .filter(e => e.day === day)
          .sort((a, b) => String(a.time || "").localeCompare(String(b.time || "")));

        const tabsHtml = teachingDays.map(d => {
          const short = d.slice(0, 3);
          const isSelected = d === activeAgendaDay;
          return `<button type="button" class="tt-day-tab${isSelected ? " is-active" : ""}" role="tab" aria-selected="${isSelected}" data-agenda-day="${d}">${short}</button>`;
        }).join("");

        const listHtml = dayEntries.length
          ? dayEntries.map(e => {
              const st = resolveTimetableState(e);
              return `
                <article class="tt-agenda-row ${st.css}">
                  <div class="tt-agenda-time">${escapeHtml(e.time || "")}</div>
                  <div class="tt-agenda-body">
                    <div class="tt-block-top">
                      <span class="tt-block-code">${escapeHtml(e.courseId || "")}</span>
                      <span class="tt-state-badge ${st.css}">${getTimetableStateIcon(st.key)}<span>${escapeHtml(st.label)}</span></span>
                    </div>
                    <div class="tt-agenda-title">${escapeHtml(e.courseName || "")}</div>
                    <div class="tt-agenda-meta">${escapeHtml(e.room || "TBD")}${e.semester ? ` · ${escapeHtml(e.semester)}` : ""}${e.remarks ? ` · ${escapeHtml(e.remarks)}` : ""}</div>
                  </div>
                </article>
              `;
            }).join("")
          : `<div class="tt-agenda-empty">No classes scheduled on ${escapeHtml(activeAgendaDay)}.</div>`;

        agendaContainer.innerHTML = `<div class="tt-day-tabs" role="tablist" aria-label="Select teaching day">${tabsHtml}</div><div class="tt-agenda-list">${listHtml}</div>`;
        agendaContainer.querySelectorAll("[data-agenda-day]").forEach(btn => {
          btn.addEventListener("click", () => renderAgenda(btn.dataset.agendaDay));
        });
      };

      renderAgenda(activeAgendaDay);
    }

    if (filterSelect) {
      filterSelect.onchange = () => initTeacherScheduleView();
    }
  } catch (err) {
    const errHtml = `<div class="empty-state" style="padding:20px; text-align:center; color:var(--cs-danger);">Error loading routine: ${escapeHtml(err.message)}</div>`;
    if (container) container.innerHTML = `<tr><td colspan="7">${errHtml}</td></tr>`;
    if (gridContainer) gridContainer.innerHTML = errHtml;
    if (agendaContainer) agendaContainer.innerHTML = errHtml;
  }
}

// ============================================================================
// 6. NOTIFICATIONS VIEW (notifications.html)
// ============================================================================

async function initNotificationsView() {
  const container = document.querySelector("[data-notifications-list]");
  if (!container) return;

  container.innerHTML = `<li style="padding:16px; text-align:center;"><div class="spinner" style="margin:0 auto 8px;"></div><p style="color:var(--color-text-muted); font-size:12px;">Loading notifications...</p></li>`;

  try {
    const notifications = await window.TeacherApi.getNotifications(50);
    const list = Array.isArray(notifications) ? notifications : [];

    if (!list.length) {
      container.innerHTML = `<li style="padding:16px; text-align:center; color:var(--color-text-muted);">No active notifications for teacher.</li>`;
      return;
    }

    container.innerHTML = list.map(n => {
      let icon = "!";
      if (n.type === "success") icon = "✓";
      else if (n.type === "danger" || n.type === "error") icon = "✕";
      else if (n.type === "warning") icon = "◷";
      else if (n.type === "info") icon = "◇";

      return `
        <li class="activity-item" data-notif-id="${n.notificationId}">
          <span class="activity-icon">${icon}</span>
          <div style="flex:1;">
            <strong>${n.title}</strong>
            <p style="margin:2px 0; color:var(--color-text-secondary); font-size:12px;">${n.message || ""}</p>
            <small style="color:var(--color-text-muted);">${n.timeAgo || new Date(n.createdAt).toLocaleDateString()}</small>
          </div>
          ${!n.isRead ? `<button class="button secondary-button" style="padding:2px 8px; font-size:11px;" data-mark-read="${n.notificationId}">Mark read</button>` : `<span style="font-size:11px; color:var(--color-text-muted);">Read</span>`}
        </li>
      `;
    }).join("");

    // Wire individual mark read buttons
    container.querySelectorAll("[data-mark-read]").forEach(btn => {
      btn.onclick = async () => {
        const id = btn.dataset.markRead;
        btn.disabled = true;
        try {
          await window.TeacherApi.markNotificationRead(id);
          await initNotificationsView();
        } catch (err) {
          notify(err.message, true);
        }
      };
    });

    const markBtn = document.querySelector("[data-mark-all-read]");
    if (markBtn) {
      markBtn.onclick = async () => {
        markBtn.disabled = true;
        try {
          await window.TeacherApi.markAllNotificationsRead();
          const badge = document.querySelector("[data-notification-count]");
          if (badge) badge.textContent = "0";
          notify("All notifications marked as read.");
          await initNotificationsView();
        } catch (err) {
          notify(err.message, true);
        } finally {
          markBtn.disabled = false;
        }
      };
    }
  } catch (err) {
    container.innerHTML = `<li style="padding:16px; text-align:center; color:var(--color-danger);">Error loading notifications: ${err.message}</li>`;
  }
}
