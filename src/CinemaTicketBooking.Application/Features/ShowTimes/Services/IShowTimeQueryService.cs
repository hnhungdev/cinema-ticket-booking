using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Services;

public interface IShowTimeQueryService
{
    Task<List<ShowTimeCalendarModel>> GetShowTimeCalendarAsync(
        GetShowTimeCalendarRequest request,
        CancellationToken ct = default);

    Task<ShowTimeDetailDto?> GetShowTimeDetailAsync(
        Guid showtimeId,
        CancellationToken ct = default);

    Task<List<ShowTimeDto>> GetShowTimesAsync(
        Guid?  cinemaId,
        Guid? movieId,
        Guid? screenId,
        DateOnly? showDate,
        CancellationToken ct = default);
}