using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Cinemas.Dtos;
using CinemaTicketBooking.Application.Features.Cinemas.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class CinemaQueryService : ICinemaQueryService
{
    private readonly AppDbContext _dbContext;

    public CinemaQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<CinemaDto>> GetCinemasAsync(CancellationToken ct = default)
    {
        return await _dbContext.Cinemas
            .AsNoTracking()
            .Select(cinema => new CinemaDto(
                cinema.Id,
                cinema.Name,
                cinema.ImageUrl,
                cinema.Address,
                cinema.IsActive,
                cinema.CreatedAt
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CinemaDropdownDto>> GetCinemaDropdownAsync(CancellationToken ct = default)
    {
        return await _dbContext.Cinemas
            .AsNoTracking()
            .OrderBy(cinema => cinema.Name)
            .Select(cinema => new CinemaDropdownDto(cinema.Id, cinema.Name))
            .ToListAsync(ct);
    }

    public async Task<List<CinemaWithScreensDropdownDto>> GetCinemasWithScreensDropdownAsync(CancellationToken ct = default)
    {
        var cinemas = await (
            from cinema in _dbContext.Cinemas.AsNoTracking()
            join screen in _dbContext.Screens.AsNoTracking()
                on cinema.Id equals screen.CinemaId into screensGroup
            where cinema.IsActive
            select new CinemaWithScreensDropdownDto(
                cinema.Id,
                cinema.Name,
                screensGroup
                    .Where(s => s.IsActive)
                    .Select(s => new ScreenDropdownDto(s.Id, s.Code, s.Type)).ToList()
            )
        ).ToListAsync(ct);

        return cinemas;
    }

    public async Task<PagedResult<CinemaDto>> GetPagedCinemasAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        CancellationToken ct = default)
    {
        var query = _dbContext.Cinemas.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(cinema =>
                cinema.Name.Contains(searchTerm));
        }

        query = query.OrderByDescending(cinema => cinema.CreatedAt);

        return await query.ToPagedResultAsync(
            cinema => new CinemaDto(
                cinema.Id,
                cinema.Name,
                cinema.ImageUrl,
                cinema.Address,
                cinema.IsActive,
                cinema.CreatedAt
            ),
            pageNumber,
            pageSize,
            ct);
    }
}