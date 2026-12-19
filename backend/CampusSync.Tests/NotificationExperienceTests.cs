using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Data;
using CampusSync.Web.Services;

namespace CampusSync.Tests;

public class NotificationExperienceTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public NotificationExperienceTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateAuthenticatedClient(int userId, string role, string email)
    {
        var customFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAuth";
                    options.DefaultChallengeScheme = "TestAuth";
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", _ => { });
            });
        });

        var client = customFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        client.DefaultRequestHeaders.Add("X-Test-Email", email);
        return client;
    }

    [Fact]
    public async Task NotificationEndpoints_WhenAnonymous_RejectAccess()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var listResp = await client.GetAsync("/Notification/List");
        Assert.True(listResp.StatusCode == HttpStatusCode.Unauthorized || listResp.StatusCode == HttpStatusCode.Redirect);

        var countResp = await client.GetAsync("/Notification/UnreadCount");
        Assert.True(countResp.StatusCode == HttpStatusCode.Unauthorized || countResp.StatusCode == HttpStatusCode.Redirect);

        var csrfJson = await client.GetStringAsync("/Account/CsrfToken");
        var token = JsonDocument.Parse(csrfJson).RootElement.GetProperty("token").GetString()!;

        var markReq = new HttpRequestMessage(HttpMethod.Post, "/Notification/MarkAsRead?notificationId=1");
        markReq.Headers.Add("X-CSRF-TOKEN", token);
        var markResp = await client.SendAsync(markReq);
        Assert.True(markResp.StatusCode == HttpStatusCode.Unauthorized || markResp.StatusCode == HttpStatusCode.Redirect);

        var markAllReq = new HttpRequestMessage(HttpMethod.Post, "/Notification/MarkAllAsRead");
        markAllReq.Headers.Add("X-CSRF-TOKEN", token);
        var markAllResp = await client.SendAsync(markAllReq);
        Assert.True(markAllResp.StatusCode == HttpStatusCode.Unauthorized || markAllResp.StatusCode == HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task PerUserListUnreadCount_AndCrossUserMarkAsRead_AreStrictlyIsolated()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var notifSvc = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var studentNotif = await notifSvc.CreateNotificationAsync(
            userId: 28,
            title: $"Student Alert {Guid.NewGuid():N}",
            message: "Assignment deadline reminder",
            type: "info",
            category: "Assignment",
            relatedEntityType: "Assignment",
            relatedEntityId: "1");

        var teacherNotif = await notifSvc.CreateNotificationAsync(
            userId: 2,
            title: $"Teacher Alert {Guid.NewGuid():N}",
            message: "Slot confirmed",
            type: "success",
            category: "Schedule",
            relatedEntityType: "ClassSchedule",
            relatedEntityId: "1");

        try
        {
            var studentClient = CreateAuthenticatedClient(28, "Student", "2302002@student.pstu.ac.bd");
            var teacherClient = CreateAuthenticatedClient(2, "Teacher", "muradul.bashir@pstu.ac.bd");

            // 1. Student list contains studentNotif with Dhaka timestamp & student TargetUrl, never teacherNotif
            var studentListJson = await studentClient.GetStringAsync("/Notification/List?limit=50");
            var studentItems = JsonDocument.Parse(studentListJson).RootElement;
            Assert.Contains(studentItems.EnumerateArray(), x =>
                x.GetProperty("notificationId").GetInt64() == studentNotif.NotificationId &&
                x.GetProperty("createdAtDhaka").GetString()!.EndsWith("BST") &&
                x.GetProperty("targetUrl").GetString() == "/student/assignments.html");
            Assert.DoesNotContain(studentItems.EnumerateArray(), x =>
                x.GetProperty("notificationId").GetInt64() == teacherNotif.NotificationId);

            // 2. Teacher list contains teacherNotif with teacher TargetUrl, never studentNotif
            var teacherListJson = await teacherClient.GetStringAsync("/Notification/List?limit=50");
            var teacherItems = JsonDocument.Parse(teacherListJson).RootElement;
            Assert.Contains(teacherItems.EnumerateArray(), x =>
                x.GetProperty("notificationId").GetInt64() == teacherNotif.NotificationId &&
                x.GetProperty("targetUrl").GetString() == "/teacher/confirmations.html");
            Assert.DoesNotContain(teacherItems.EnumerateArray(), x =>
                x.GetProperty("notificationId").GetInt64() == studentNotif.NotificationId);

            // 3. Teacher attempting to MarkAsRead Student's notification gets success=false
            var csrfJson = await teacherClient.GetStringAsync("/Account/CsrfToken");
            var csrfToken = JsonDocument.Parse(csrfJson).RootElement.GetProperty("token").GetString()!;
            var crossReq = new HttpRequestMessage(HttpMethod.Post, $"/Notification/MarkAsRead?notificationId={studentNotif.NotificationId}");
            crossReq.Headers.Add("X-CSRF-TOKEN", csrfToken);
            var crossResp = await teacherClient.SendAsync(crossReq);
            Assert.Equal(HttpStatusCode.OK, crossResp.StatusCode);
            Assert.False(JsonDocument.Parse(await crossResp.Content.ReadAsStringAsync()).RootElement.GetProperty("success").GetBoolean());

            var stillUnread = await db.Notifications.AsNoTracking().FirstAsync(n => n.NotificationId == studentNotif.NotificationId);
            Assert.False(stillUnread.IsRead);

            // 4. Teacher MarkAllAsRead leaves Student's notification unread
            var markAllReq = new HttpRequestMessage(HttpMethod.Post, "/Notification/MarkAllAsRead");
            markAllReq.Headers.Add("X-CSRF-TOKEN", csrfToken);
            var markAllResp = await teacherClient.SendAsync(markAllReq);
            Assert.Equal(HttpStatusCode.OK, markAllResp.StatusCode);

            var studentStillUnread = await db.Notifications.AsNoTracking().FirstAsync(n => n.NotificationId == studentNotif.NotificationId);
            Assert.False(studentStillUnread.IsRead);
        }
        finally
        {
            await db.Notifications.Where(n => n.NotificationId == studentNotif.NotificationId || n.NotificationId == teacherNotif.NotificationId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task TargetUrl_ForCrAndAdminRoles_ResolvesSafeRelativeRoutes()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var notifSvc = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var crNotif = await notifSvc.CreateNotificationAsync(
            userId: 37,
            title: "CR Notice Update",
            message: "New section notice",
            type: "info",
            category: "Notice",
            relatedEntityType: "Notice",
            relatedEntityId: "1");

        var adminNotif = await notifSvc.CreateNotificationAsync(
            userId: 1,
            title: "Admin Reservation Alert",
            message: "Slot reserved",
            type: "info",
            category: "Reservation",
            relatedEntityType: "SlotReservation",
            relatedEntityId: "1");

        try
        {
            var crClient = CreateAuthenticatedClient(37, "Student,ClassRepresentative", "2302014@student.pstu.ac.bd");
            var crJson = await crClient.GetStringAsync("/Notification/List?limit=20");
            var crItem = JsonDocument.Parse(crJson).RootElement.EnumerateArray()
                .First(x => x.GetProperty("notificationId").GetInt64() == crNotif.NotificationId);
            Assert.Equal("/cr/notices.html", crItem.GetProperty("targetUrl").GetString());

            var adminClient = CreateAuthenticatedClient(1, "Administrator", "tanvir@admin.pstu.ac.bd");
            var adminJson = await adminClient.GetStringAsync("/Notification/List?limit=20");
            var adminItem = JsonDocument.Parse(adminJson).RootElement.EnumerateArray()
                .First(x => x.GetProperty("notificationId").GetInt64() == adminNotif.NotificationId);
            Assert.Equal("/admin/reservations.html", adminItem.GetProperty("targetUrl").GetString());
        }
        finally
        {
            await db.Notifications.Where(n => n.NotificationId == crNotif.NotificationId || n.NotificationId == adminNotif.NotificationId).ExecuteDeleteAsync();
        }
    }
}
