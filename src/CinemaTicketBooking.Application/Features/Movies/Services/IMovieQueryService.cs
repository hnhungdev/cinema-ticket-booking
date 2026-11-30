using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Movies.Dtos;

namespace CinemaTicketBooking.Application.Features.Movies.Services;

public interface IMovieQueryService
{
    Task<List<MovieDto>> GetMoviesAsync(CancellationToken ct = default);

    Task<MovieDto?> GetMovieByIdAsync(Guid id, CancellationToken ct = default);

    Task<List<MovieDto>> GetUpcomingAndNowShowingMoviesAsync(CancellationToken ct = default);

    Task<PagedResult<MovieDto>> GetPagedMoviesAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        MovieStatus? status,
        CancellationToken ct = default);
        
    Task<List<MovieDropdownDto>> GetActiveMoviesAsync(CancellationToken ct = default);
}