using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IResourceService
{
    Task<List<ResourceDto>> GetOfferingResourcesAsync(int offeringId, int userId, CancellationToken ct = default);
    Task<ResourceDto?> GetResourceByIdAsync(int resourceId, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message, ResourceDto? Resource)> CreateResourceAsync(CreateResourceRequest request, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message, ResourceDto? Resource)> UpdateResourceAsync(UpdateResourceRequest request, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message)> DeleteResourceAsync(int resourceId, int userId, CancellationToken ct = default);
    Task<(bool Success, string Message, string? FilePath, string? ContentType, string? DownloadName)> GetResourceFileForDownloadAsync(int resourceId, int userId, CancellationToken ct = default);
    string? ResolvePhysicalPath(string storagePath);
}
