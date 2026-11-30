using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Screens.Dtos;

namespace CinemaTicketBooking.Application.Features.Screens.Services;

public interface IScreenQueryService
{
    Task<PagedResult<ScreenDto>> GetPagedScreensAsync(
        int pageNumber,
        int pageSize,
        Guid? cinemaId,
        string? searchTerm,
        CancellationToken ct = default);

    Task<ScreenDetailDto?> GetByIdWithSeatsAsync(
        Guid id,
        CancellationToken ct = default);
}