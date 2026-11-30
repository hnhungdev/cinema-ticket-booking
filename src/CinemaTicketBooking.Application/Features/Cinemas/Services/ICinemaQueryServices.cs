using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Cinemas.Dtos;

namespace CinemaTicketBooking.Application.Features.Cinemas.Services;

public interface ICinemaQueryService
{
    Task<List<CinemaDto>> GetCinemasAsync(CancellationToken ct = default);
    
    Task<IReadOnlyList<CinemaDropdownDto>> GetCinemaDropdownAsync(CancellationToken ct = default);

    Task<List<CinemaWithScreensDropdownDto>> GetCinemasWithScreensDropdownAsync(CancellationToken ct = default);

    Task<PagedResult<CinemaDto>> GetPagedCinemasAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        CancellationToken ct = default);
}