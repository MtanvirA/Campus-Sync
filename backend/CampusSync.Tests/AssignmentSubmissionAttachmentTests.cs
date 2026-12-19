using System.IO.Compression;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class AssignmentSubmissionAttachmentTests : IClassFixture<CampusSyncTestWebApplicationFactory>, IDisposable
{
    private readonly CampusSyncTestWebApplicationFactory _factory;
    private readonly string _tempStorageDir;

    public AssignmentSubmissionAttachmentTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
        _tempStorageDir = Path.Combine(Path.GetTempPath(), $"campussync-sub-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempStorageDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempStorageDir))
            {
                Directory.Delete(_tempStorageDir, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup
        }
    }

    private WebApplicationFactory<Program> CreateIsolatedFactory()
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["CampusSync:SubmissionUploads:StoragePath"] = _tempStorageDir
                });
            });
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAuth";
                    options.DefaultChallengeScheme = "TestAuth";
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", _ => { });
            });
        });
    }

    private static IFormFile CreateFormFile(byte[] bytes, string fileName, string contentType)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static byte[] CreateMinimalOfficeZip(string partPath)
    {
        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var ctEntry = archive.CreateEntry("[Content_Types].xml");
            using (var sw = new StreamWriter(ctEntry.Open(), Encoding.UTF8))
            {
                sw.Write("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>");
            }
            var docEntry = archive.CreateEntry(partPath);
            using (var sw = new StreamWriter(docEntry.Open(), Encoding.UTF8))
            {
                sw.Write("<document/>");
            }
        }
        return ms.ToArray();
    }

    private async Task<Assignment> CreateTestAssignmentAsync(CampusSyncDbContext db, DateTime deadlineUtc)
    {
        await db.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");
        var assignment = new Assignment
        {
            OfferingId = 1,
            TeacherId = 1,
            Title = $"Attachment Test Assignment {Guid.NewGuid():N}",
            Description = "Secure upload test",
            Deadline = deadlineUtc,
            MaxMarks = 20,
            CreatedAt = DateTime.UtcNow
        };
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync();
        return assignment;
    }

    private async Task CleanupAssignmentAsync(CampusSyncDbContext db, int assignmentId)
    {
        await db.AssignmentSubmissions.Where(s => s.AssignmentId == assignmentId).ExecuteDeleteAsync();
        await db.AssignmentExtensions.Where(e => e.AssignmentId == assignmentId).ExecuteDeleteAsync();
        await db.Assignments.Where(a => a.AssignmentId == assignmentId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task ValidPdfDocxAndSourceUpload_Succeeds_AndAuthorizedDownloadWorks_WhileUnauthorizedDenied()
    {
        using var factory = CreateIsolatedFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var submissionSvc = scope.ServiceProvider.GetRequiredService<IAssignmentSubmissionService>();

        var assignment = await CreateTestAssignmentAsync(db, DateTime.UtcNow.AddHours(4));
        try
        {
            // 1. Valid PDF upload by enrolled Student (UserId 28)
            var pdfBytes = "%PDF-1.4\n%CampusSync student submission\n"u8.ToArray();
            var pdfFile = CreateFormFile(pdfBytes, "lab_report.pdf", "application/pdf");
            var res = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Lab 1 PDF",
                File = pdfFile
            }, userId: 28);

            Assert.True(res.Success, res.Message);
            Assert.NotNull(res.Submission);
            Assert.True(res.Submission!.HasStoredFile);
            Assert.Equal("lab_report.pdf", res.Submission.AttachmentFileName);
            Assert.Contains("/AssignmentSubmission/Download", res.Submission.DownloadUrl);

            // Stored file is outside wwwroot in _tempStorageDir
            var storedFiles = Directory.GetFiles(_tempStorageDir, "*", SearchOption.AllDirectories);
            Assert.Single(storedFiles);
            Assert.DoesNotContain("wwwroot", storedFiles[0], StringComparison.OrdinalIgnoreCase);

            // 2. Submission owner (UserId 28) can download
            var ownerDl = await submissionSvc.GetSubmissionFileForDownloadAsync(res.Submission.SubmissionId, userId: 28);
            Assert.True(ownerDl.Success, ownerDl.Message);
            Assert.Equal(pdfBytes, await File.ReadAllBytesAsync(ownerDl.FilePath!));

            // 3. Assigned teacher (UserId 2) can download
            var teacherDl = await submissionSvc.GetSubmissionFileForDownloadAsync(res.Submission.SubmissionId, userId: 2);
            Assert.True(teacherDl.Success, teacherDl.Message);

            // 4. Another student cannot download
            var otherStudent = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.UserId != 28);
            if (otherStudent != null)
            {
                var deniedStudentDl = await submissionSvc.GetSubmissionFileForDownloadAsync(res.Submission.SubmissionId, otherStudent.UserId);
                Assert.False(deniedStudentDl.Success);
            }

            // 5. Unrelated teacher (TeacherId != 1) cannot download
            var otherTeacher = await db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.TeacherId != 1 && t.Status == "Active");
            if (otherTeacher != null)
            {
                var deniedTeacherDl = await submissionSvc.GetSubmissionFileForDownloadAsync(res.Submission.SubmissionId, otherTeacher.UserId);
                Assert.False(deniedTeacherDl.Success);
            }

            // 6. Valid DOCX and Python source uploads also succeed
            var docxBytes = CreateMinimalOfficeZip("word/document.xml");
            var docxRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "DOCX submission",
                File = CreateFormFile(docxBytes, "report.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            }, userId: 28);
            Assert.True(docxRes.Success, docxRes.Message);

            var pyBytes = "print('Hello PSTU CSE')\n"u8.ToArray();
            var pyRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Python solution",
                File = CreateFormFile(pyBytes, "solution.py", "text/x-python")
            }, userId: 28);
            Assert.True(pyRes.Success, pyRes.Message);
        }
        finally
        {
            await CleanupAssignmentAsync(db, assignment.AssignmentId);
        }
    }

    [Fact]
    public async Task InvalidExtensionSignatureDoubleExtOversizedAndTraversal_AreRejectedWithoutOrphanFiles()
    {
        using var factory = CreateIsolatedFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var submissionSvc = scope.ServiceProvider.GetRequiredService<IAssignmentSubmissionService>();

        var assignment = await CreateTestAssignmentAsync(db, DateTime.UtcNow.AddHours(4));
        try
        {
            // 1. Disallowed executable extension
            var exeRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Exe attempt",
                File = CreateFormFile([0x4D, 0x5A, 0x90, 0x00], "payload.exe", "application/octet-stream")
            }, userId: 28);
            Assert.False(exeRes.Success);

            // 2. Double-extension trick
            var dblRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Double ext",
                File = CreateFormFile("%PDF-1.4\n"u8.ToArray(), "report.exe.pdf", "application/pdf")
            }, userId: 28);
            Assert.False(dblRes.Success);

            // 3. Invalid PDF signature
            var badSigRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Fake PDF",
                File = CreateFormFile("<html>not a pdf</html>"u8.ToArray(), "notes.pdf", "application/pdf")
            }, userId: 28);
            Assert.False(badSigRes.Success);

            // 4. Plain ZIP renamed to .docx (missing word/ part)
            var fakeDocxRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Fake DOCX",
                File = CreateFormFile(CreateMinimalOfficeZip("random/file.txt"), "fake.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            }, userId: 28);
            Assert.False(fakeDocxRes.Success);

            // 5. Binary NUL bytes disguised as .py
            var binaryPyRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Binary py",
                File = CreateFormFile([0x01, 0x00, 0x02, 0x03], "hack.py", "text/plain")
            }, userId: 28);
            Assert.False(binaryPyRes.Success);

            // 6. Oversized (> 15 MB)
            var oversizedFile = new FormFile(Stream.Null, 0, 16L * 1024 * 1024, "file", "huge.pdf")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };
            var bigRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Too large",
                File = oversizedFile
            }, userId: 28);
            Assert.False(bigRes.Success);

            // 7. Path traversal filename is stripped to safe basename and stored strictly inside _tempStorageDir
            var travRes = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Traversal filename test",
                File = CreateFormFile("%PDF-1.4\n"u8.ToArray(), "../../evil.pdf", "application/pdf")
            }, userId: 28);
            Assert.True(travRes.Success, travRes.Message);
            Assert.Equal("evil.pdf", travRes.Submission!.AttachmentFileName);
            var allFiles = Directory.GetFiles(_tempStorageDir, "*", SearchOption.AllDirectories);
            Assert.Single(allFiles);
            Assert.StartsWith(Path.GetFullPath(_tempStorageDir), Path.GetFullPath(allFiles[0]), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await CleanupAssignmentAsync(db, assignment.AssignmentId);
        }
    }

    [Fact]
    public async Task NonEnrolledStudent_DeadlineRejection_Extension_AndResubmissionReplacement_WorkSafely()
    {
        using var factory = CreateIsolatedFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var submissionSvc = scope.ServiceProvider.GetRequiredService<IAssignmentSubmissionService>();
        var assignmentSvc = scope.ServiceProvider.GetRequiredService<IAssignmentService>();

        var deadline = DateTime.UtcNow.AddHours(2);
        var assignment = await CreateTestAssignmentAsync(db, deadline);
        try
        {
            // 1. Non-enrolled student cannot submit
            var nonEnrolled = await db.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => !db.CourseEnrollments.Any(ce => ce.StudentId == s.StudentId && ce.OfferingId == 1 && ce.Status == "Enrolled"));
            if (nonEnrolled != null)
            {
                var denied = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
                {
                    AssignmentId = assignment.AssignmentId,
                    ContentNotes = "Not enrolled",
                    File = CreateFormFile("%PDF-1.4\n"u8.ToArray(), "unauth.pdf", "application/pdf")
                }, userId: nonEnrolled.UserId);
                Assert.False(denied.Success);
            }

            // 2. Late submission blocked without leaving orphan files
            var lateDenied = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "Late",
                File = CreateFormFile("%PDF-1.4\n"u8.ToArray(), "late.pdf", "application/pdf")
            }, userId: 28, submissionTimeUtc: deadline.AddMinutes(15));
            Assert.False(lateDenied.Success);
            Assert.Empty(Directory.GetFiles(_tempStorageDir, "*", SearchOption.AllDirectories));

            // 3. Initial on-time submission + grade
            var first = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "V1",
                File = CreateFormFile("%PDF-1.4\nV1"u8.ToArray(), "v1.pdf", "application/pdf")
            }, userId: 28, submissionTimeUtc: deadline.AddMinutes(-30));
            Assert.True(first.Success, first.Message);
            var filesAfterV1 = Directory.GetFiles(_tempStorageDir, "*", SearchOption.AllDirectories);
            Assert.Single(filesAfterV1);
            var v1DiskPath = filesAfterV1[0];

            var graded = await submissionSvc.GradeSubmissionAsync(new GradeSubmissionRequest
            {
                SubmissionId = first.Submission!.SubmissionId,
                MarksAwarded = 15,
                Feedback = "Initial grade"
            }, userId: 2);
            Assert.True(graded.Success, graded.Message);

            // 4. Grant extension and resubmit V2 -> old V1 file cleaned up, stale grade cleared
            var ext = await assignmentSvc.GrantExtensionAsync(new GrantExtensionRequest
            {
                AssignmentId = assignment.AssignmentId,
                StudentId = 1,
                ExtendedDeadline = deadline.AddHours(3),
                Reason = "Medical"
            }, userId: 2);
            Assert.True(ext.Success, ext.Message);

            var second = await submissionSvc.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = assignment.AssignmentId,
                ContentNotes = "V2",
                File = CreateFormFile("%PDF-1.4\nV2"u8.ToArray(), "v2.pdf", "application/pdf")
            }, userId: 28, submissionTimeUtc: deadline.AddMinutes(30));
            Assert.True(second.Success, second.Message);
            Assert.Equal("Submitted", second.Submission!.Status);
            Assert.Null(second.Submission.MarksAwarded);
            Assert.Null(second.Submission.Feedback);

            Assert.False(File.Exists(v1DiskPath));
            var filesAfterV2 = Directory.GetFiles(_tempStorageDir, "*", SearchOption.AllDirectories);
            Assert.Single(filesAfterV2);
        }
        finally
        {
            await CleanupAssignmentAsync(db, assignment.AssignmentId);
        }
    }

    [Fact]
    public async Task MultipartUploadAndDownloadEndpoint_EnforcesAuthAndReturnsFile()
    {
        using var factory = CreateIsolatedFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var assignment = await CreateTestAssignmentAsync(db, DateTime.UtcNow.AddHours(4));

        try
        {
            var studentClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            studentClient.DefaultRequestHeaders.Add("X-Test-Role", "Student");
            studentClient.DefaultRequestHeaders.Add("X-Test-UserId", "28");
            studentClient.DefaultRequestHeaders.Add("X-Test-Email", "2302002@student.pstu.ac.bd");

            var csrfJson = await studentClient.GetStringAsync("/Account/CsrfToken");
            var csrfToken = System.Text.Json.JsonDocument.Parse(csrfJson).RootElement.GetProperty("token").GetString()!;

            var pdfBytes = "%PDF-1.4\nHTTP multipart test"u8.ToArray();
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(assignment.AssignmentId.ToString()), "assignmentId");
            form.Add(new StringContent("HTTP upload notes"), "contentNotes");
            var fileContent = new ByteArrayContent(pdfBytes);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            form.Add(fileContent, "file", "http_solution.pdf");

            var uploadReq = new HttpRequestMessage(HttpMethod.Post, "/AssignmentSubmission/Submit") { Content = form };
            uploadReq.Headers.Add("X-CSRF-TOKEN", csrfToken);
            var uploadResp = await studentClient.SendAsync(uploadReq);
            Assert.Equal(HttpStatusCode.OK, uploadResp.StatusCode);

            var subJson = System.Text.Json.JsonDocument.Parse(await uploadResp.Content.ReadAsStringAsync());
            var submissionId = subJson.RootElement.GetProperty("submission").GetProperty("submissionId").GetInt32();

            // Teacher downloads via HTTP
            var teacherClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            teacherClient.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
            teacherClient.DefaultRequestHeaders.Add("X-Test-UserId", "2");
            teacherClient.DefaultRequestHeaders.Add("X-Test-Email", "muradul.bashir@pstu.ac.bd");

            var dlResp = await teacherClient.GetAsync($"/AssignmentSubmission/Download?submissionId={submissionId}");
            Assert.Equal(HttpStatusCode.OK, dlResp.StatusCode);
            Assert.Equal(pdfBytes, await dlResp.Content.ReadAsByteArrayAsync());

            // Unrelated student receives 404 without leaking file existence
            var otherClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            otherClient.DefaultRequestHeaders.Add("X-Test-Role", "Student");
            otherClient.DefaultRequestHeaders.Add("X-Test-UserId", "29");
            otherClient.DefaultRequestHeaders.Add("X-Test-Email", "other@student.pstu.ac.bd");

            var deniedResp = await otherClient.GetAsync($"/AssignmentSubmission/Download?submissionId={submissionId}");
            Assert.Equal(HttpStatusCode.NotFound, deniedResp.StatusCode);
        }
        finally
        {
            await CleanupAssignmentAsync(db, assignment.AssignmentId);
        }
    }
}
