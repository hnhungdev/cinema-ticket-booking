using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Screens.Dtos;
using CinemaTicketBooking.Application.Features.Screens.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class ScreenQueryService : IScreenQueryService
{
    private readonly AppDbContext _dbContext;

    public ScreenQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<ScreenDto>> GetPagedScreensAsync(
        int pageNumber,
        int pageSize,
        Guid? cinemaId,
        string? searchTerm,
        CancellationToken ct = default)
    {
        var query = _dbContext.Screens.AsNoTracking().AsQueryable();

        if (cinemaId.HasValue)
        {
            query = query.Where(screen => screen.CinemaId == cinemaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(screen => screen.Code.Contains(searchTerm));
        }

        query = query.OrderByDescending(screen => screen.CreatedAt);

        return await query.ToPagedResultAsync(
             screen => new ScreenDto(
                 screen.Id,
                 screen.CinemaId,
                 screen.Code,
                 screen.RowCount,
                 screen.ColumnCount,
                 screen.TotalSeats,
                 screen.SeatMap,
                 screen.Type,
                 screen.IsActive,
                 screen.Seats.Count(seat => seat.IsActive),
                 screen.CreatedAt
             ),
             pageNumber,
             pageSize,
             ct);
    }

    public async Task<ScreenDetailDto?> GetByIdWithSeatsAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await _dbContext.Screens
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new ScreenDetailDto(
                x.Id,
                x.CinemaId,
                x.Code,
                x.RowCount,
                x.ColumnCount,
                x.TotalSeats,
                x.SeatMap,
                x.Type,
                x.IsActive,
                x.CreatedAt,
                x.Seats
                    .OrderBy(s => s.Row)
                    .ThenBy(s => s.Column)
                    .Select(s => new ScreenSeatDto(
                        s.Id,
                        s.SeatCode,
                        s.Row,
                        s.Column,
                        s.ColSpan,
                        s.Type,
                        s.IsActive))
                    .ToList()))
            .FirstOrDefaultAsync(ct);
    }
}