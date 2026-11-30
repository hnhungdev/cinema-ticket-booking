using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Concessions.Dtos;
using CinemaTicketBooking.Application.Features.Concessions.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class ConcessionQueryService : IConcessionQueryService
{
    private readonly AppDbContext _dbContext;

    public ConcessionQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ConcessionDto>> GetConcessionsAsync(CancellationToken ct = default)
    {
        return await _dbContext.Concessions
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ConcessionDto(
                x.Id,
                x.Name,
                x.Price,
                x.ImageUrl,
                x.IsActive,
                x.CreatedAt))
            .ToListAsync(ct);
    }


    public async Task<PagedResult<ConcessionDto>> GetPagedConcessionsAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        CancellationToken ct = default)
    {
        var query = _dbContext.Concessions.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var keyword = searchTerm.Trim();
            query = query.Where(x => x.Name.Contains(keyword));
        }

        query = query.OrderByDescending(x => x.CreatedAt);

        return await query.ToPagedResultAsync(
            concession => new ConcessionDto(
                concession.Id,
                concession.Name,
                concession.Price,
                concession.ImageUrl,
                concession.IsActive,
                concession.CreatedAt)
        , pageNumber, pageSize, ct);
    }
}