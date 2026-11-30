using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class MovieQueryService : IMovieQueryService
{
    private readonly AppDbContext _dbContext;

    public MovieQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<MovieDto>> GetMoviesAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var movies = await _dbContext.Movies
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new MovieDto(
                x.Id,
                x.Name,
                x.Description,
                x.ImageUrl,
                x.Studio,
                x.Director,
                x.OfficialTrailerUrl,
                x.Duration,
                x.Genre,
                x.GetStatus(today),
                x.ReleaseDate,
                x.EndDate))
            .ToListAsync(ct);

        return movies;
    }

    public async Task<MovieDto?> GetMovieByIdAsync(Guid id, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var movie = await _dbContext.Movies
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new MovieDto(
                x.Id,
                x.Name,
                x.Description,
                x.ImageUrl,
                x.Studio,
                x.Director,
                x.OfficialTrailerUrl,
                x.Duration,
                x.Genre,
                x.GetStatus(today),
                x.ReleaseDate,
                x.EndDate))
            .FirstOrDefaultAsync(ct);

        return movie;
    }

    public async Task<List<MovieDto>> GetUpcomingAndNowShowingMoviesAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var movies = await _dbContext.Movies
            .AsNoTracking()
            .Where(x => x.EndDate.HasValue == false || x.EndDate >= today)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new MovieDto(
                x.Id,
                x.Name,
                x.Description,
                x.ImageUrl,
                x.Studio,
                x.Director,
                x.OfficialTrailerUrl,
                x.Duration,
                x.Genre,
                x.GetStatus(today),
                x.ReleaseDate,
                x.EndDate))
            .ToListAsync(ct);

        return movies;
    }
    public async Task<PagedResult<MovieDto>> GetPagedMoviesAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        MovieStatus? status,
        CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var query = _dbContext.Movies
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(x =>
            x.Name.Contains(searchTerm) ||
            x.Studio.Contains(searchTerm) ||
            x.Director.Contains(searchTerm));
        }

        if (status.HasValue)
        {
            query = status.Value switch
            {
                MovieStatus.Upcoming =>
                    query.Where(x => today < x.ReleaseDate),

                MovieStatus.NowShowing =>
                    query.Where(x =>
                        today >= x.ReleaseDate &&
                        (!x.EndDate.HasValue || today <= x.EndDate.Value)),

                MovieStatus.NoShow =>
                    query.Where(x =>
                        x.EndDate.HasValue &&
                        today > x.EndDate.Value),

                _ => query
            };
        }

        query = query.OrderByDescending(x => x.CreatedAt);

        return await query.ToPagedResultAsync(
            movie => new MovieDto(
                movie.Id,
                movie.Name,
                movie.Description,
                movie.ImageUrl,
                movie.Studio,
                movie.Director,
                movie.OfficialTrailerUrl,
                movie.Duration,
                movie.Genre,
                movie.GetStatus(today),
                movie.ReleaseDate,
                movie.EndDate)
            , pageNumber, pageSize, ct);
    }

    public async Task<List<MovieDropdownDto>> GetActiveMoviesAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var movies = await _dbContext.Movies
            .AsNoTracking()
            .Where(x => x.EndDate.HasValue == false || x.EndDate >= today)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new MovieDropdownDto(x.Id, x.Name))
            .ToListAsync(ct);

        return movies;
    }
}