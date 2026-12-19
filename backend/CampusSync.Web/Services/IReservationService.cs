using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public interface IReservationService
{
    Task<List<AvailableReleasedSlotDto>> GetAvailableReleasedSlotsAsync(
        DateOnly? targetDate = null,
        CancellationToken ct = default);

    Task<List<AvailableReleasedSlotDto>> GetAvailableReleasedSlotsAsync(
        DateOnly? targetDate,
        DateTime? currentUtc,
        CancellationToken ct = default);

    Task<(bool Success, string? Error, SlotReservationDto? Reservation)> CreateReservationAsync(
        CreateReservationRequest request,
        int teacherUserId,
        CancellationToken ct = default);

    Task<(bool Success, string? Error, SlotReservationDto? Reservation)> CreateReservationAsync(
        CreateReservationRequest request,
        int teacherUserId,
        DateTime? currentUtc,
        CancellationToken ct = default);

    Task<(bool Success, string? Error)> CancelReservationAsync(
        int reservationId,
        int teacherUserId,
        CancellationToken ct = default);

    Task<List<SlotReservationDto>> GetTeacherReservationsAsync(
        int teacherId,
        CancellationToken ct = default);

    Task<SlotReservationDto?> GetReservationByIdAsync(
        int reservationId,
        CancellationToken ct = default);
}
