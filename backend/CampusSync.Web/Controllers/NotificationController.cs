using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class NotificationController : Controller
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICampusCalendarService _calendarService;

    public NotificationController(
        INotificationService notificationService,
        ICurrentUserService currentUserService,
        ICampusCalendarService? calendarService = null)
    {
        _notificationService = notificationService;
        _currentUserService = currentUserService;
        _calendarService = calendarService ?? new CampusCalendarService();
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int limit = 50, CancellationToken ct = default)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var clampedLimit = Math.Clamp(limit, 1, 200);
        var notifications = await _notificationService.GetUserNotificationsAsync(userId.Value, clampedLimit, ct);
        var dtos = notifications.Select(n => new NotificationViewModel
        {
            NotificationId = n.NotificationId,
            UserId = n.UserId,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            Category = n.Category,
            RelatedEntityType = n.RelatedEntityType,
            RelatedEntityId = n.RelatedEntityId,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt,
            CreatedAtDhaka = FormatDhakaTimestamp(n.CreatedAt),
            TimeAgo = FormatTimeAgo(n.CreatedAt),
            TargetUrl = ResolveTargetUrl(n.Category, n.RelatedEntityType, User)
        }).ToList();

        return Json(dtos);
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount(CancellationToken ct = default)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var count = await _notificationService.GetUnreadCountAsync(userId.Value, ct);
        return Json(new { unreadCount = count });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead([FromForm] long? notificationId, [FromQuery] long? qNotificationId, CancellationToken ct = default)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var targetId = notificationId ?? qNotificationId ?? 0;
        if (targetId <= 0 && Request.Query.TryGetValue("notificationId", out var qIdStr) && long.TryParse(qIdStr.FirstOrDefault(), out var qIdVal))
        {
            targetId = qIdVal;
        }
        if (targetId <= 0 && Request.HasFormContentType && long.TryParse(Request.Form["notificationId"], out var fId))
        {
            targetId = fId;
        }

        if (targetId <= 0) return BadRequest(new { success = false, message = "Invalid notification ID." });

        var success = await _notificationService.MarkAsReadAsync(targetId, userId.Value, ct);
        return Json(new { success });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct = default)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var updatedCount = await _notificationService.MarkAllAsReadAsync(userId.Value, ct);
        return Json(new { success = true, markedCount = updatedCount });
    }

    private string FormatDhakaTimestamp(DateTime utcDate)
    {
        var utc = DateTime.SpecifyKind(utcDate, DateTimeKind.Utc);
        var dhaka = TimeZoneInfo.ConvertTimeFromUtc(utc, _calendarService.CampusTimeZone);
        return dhaka.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture) + " BST";
    }

    private static string ResolveTargetUrl(string? category, string? relatedEntityType, ClaimsPrincipal user)
    {
        var cat = (category ?? string.Empty).Trim();
        var ent = (relatedEntityType ?? string.Empty).Trim();

        if (user.IsInRole("Administrator"))
        {
            return (cat, ent) switch
            {
                ("Reservation", _) or (_, "SlotReservation") => "/admin/reservations.html",
                ("Notice", _) or (_, "Notice") => "/admin/notices.html",
                ("Schedule", _) or (_, "ClassSchedule") or (_, "AutoRelease") => "/admin/courses.html",
                _ => "/admin/dashboard.html"
            };
        }

        if (user.IsInRole("Teacher"))
        {
            return (cat, ent) switch
            {
                ("Reservation", _) or (_, "SlotReservation") => "/teacher/reservations.html",
                ("Schedule", _) or (_, "ClassSchedule") or (_, "AutoRelease") => "/teacher/confirmations.html",
                ("Assignment", _) or (_, "Assignment") or (_, "AssignmentSubmission") => "/teacher/assignments.html",
                ("Resource", _) or (_, "CourseResource") => "/teacher/resources.html",
                ("Notice", _) or (_, "Notice") => "/teacher/courses.html",
                _ => "/teacher/notifications.html"
            };
        }

        if (user.IsInRole("ClassRepresentative"))
        {
            return (cat, ent) switch
            {
                ("Notice", _) or (_, "Notice") => "/cr/notices.html",
                ("Schedule", _) or ("Reservation", _) or (_, "ClassSchedule") or (_, "AutoRelease") or (_, "SlotReservation") => "/cr/schedule.html",
                ("Assignment", _) or (_, "Assignment") or (_, "AssignmentSubmission") => "/student/assignments.html",
                ("Resource", _) or (_, "CourseResource") => "/student/resources.html",
                _ => "/cr/notifications.html"
            };
        }

        return (cat, ent) switch
        {
            ("Schedule", _) or ("Reservation", _) or (_, "ClassSchedule") or (_, "AutoRelease") or (_, "SlotReservation") => "/student/timetable.html",
            ("Assignment", _) or (_, "Assignment") or (_, "AssignmentSubmission") => "/student/assignments.html",
            ("Resource", _) or (_, "CourseResource") => "/student/resources.html",
            ("Notice", _) or (_, "Notice") => "/student/notices.html",
            _ => "/student/notifications.html"
        };
    }

    private string FormatTimeAgo(DateTime utcDate)
    {
        var diff = _calendarService.GetCampusNowUtc() - utcDate;
        if (diff.TotalMinutes < 1) return "Just now";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} min ago";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} hr ago";
        if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} day(s) ago";
        return FormatDhakaTimestamp(utcDate);
    }
}
