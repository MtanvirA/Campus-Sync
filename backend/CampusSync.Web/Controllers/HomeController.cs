using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

public class HomeController : Controller
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ILogger<HomeController> _logger;

    public HomeController(CampusSyncDbContext dbContext, ILogger<HomeController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public IActionResult Index()
    {
        return LocalRedirect("/index.html");
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var model = new DatabaseStatusViewModel();

        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(ct);
            model.IsConnected = canConnect;

            if (canConnect)
            {
                // Execute harmless read queries to verify EF Core mapping and data layer
                model.ActiveUserCount = await _dbContext.Users.CountAsync(u => u.IsActive, ct);
                model.ActiveTeacherCount = await _dbContext.Teachers.CountAsync(t => t.Status == "Active", ct);
                model.ActiveStudentCount = await _dbContext.Students.CountAsync(s => s.Status == "Active", ct);
                model.ActiveCourseCount = await _dbContext.Courses.CountAsync(c => c.IsActive, ct);
                model.AvailableRoomCount = await _dbContext.Rooms.CountAsync(r => r.IsAvailable, ct);
                model.MasterRoutineCount = await _dbContext.ClassSchedules.CountAsync(cs => cs.IsVerified, ct);
                model.TotalAuditLogs = await _dbContext.AuditLogs.CountAsync(ct);
                model.DiagnosticMessage = "Connection to SQL Server and CampusSyncDB verified successfully.";

                _logger.LogInformation("Database health check: Connected to CampusSyncDB with {UserCount} active users.", model.ActiveUserCount);
            }
            else
            {
                model.DiagnosticMessage = "Unable to establish connection to CampusSyncDB.";
                _logger.LogWarning("Database health check: CanConnect returned false.");
            }
        }
        catch (Exception ex)
        {
            model.IsConnected = false;
            model.DiagnosticMessage = "Database connectivity check failed. See server logs for details.";
            _logger.LogError(ex, "Database connection test failed.");
        }

        return View(model);
    }

    [HttpGet("health")]
    [AllowAnonymous]
    public async Task<IActionResult> Health(CancellationToken ct)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(ct);
            if (canConnect)
            {
                return Ok(new
                {
                    status = "Healthy",
                    database = "Connected",
                    timestamp = DateTime.UtcNow
                });
            }
            return StatusCode(503, new { status = "Unhealthy", database = "Disconnected" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check exception.");
            return StatusCode(503, new { status = "Unhealthy", database = "Error" });
        }
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
