using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using CinemaTicketBooking.Application.Features.ShowTimes.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class ShowTimeQueryService(AppDbContext dbContext) : IShowTimeQueryService
{
    public async Task<List<ShowTimeCalendarModel>> GetShowTimeCalendarAsync(
        GetShowTimeCalendarRequest request,
        CancellationToken ct = default)
    {
        var showTimesQuery = dbContext.ShowTimes
            .AsNoTracking()
            .Where(st => st.ShowDate == request.Date);

        if (request.CinemaId.HasValue)
        {
            showTimesQuery = showTimesQuery.Where(st => st.CinemaId == request.CinemaId.Value);
        }

        return await (
            from st in showTimesQuery
            join m in dbContext.Movies on st.MovieId equals m.Id
            join s in dbContext.Screens on st.ScreenId equals s.Id
            join c in dbContext.Cinemas on st.CinemaId equals c.Id
            orderby st.StartAt
            select new ShowTimeCalendarModel
            {
                SelectedDate = request.Date,
                ShowtimeId = st.Id,
                CinemaId = st.CinemaId,
                CinemaName = c.Name,
                ScreenId = st.ScreenId,
                ScreenCode = s.Code,
                ScreenType = s.Type,
                MovieId = st.MovieId,
                MovieName = m.Name,
                StartAt = st.StartAt,
                EndAt = st.EndAt
            }
        ).ToListAsync(ct);
    }

    public async Task<ShowTimeDetailDto?> GetShowTimeDetailAsync(
        Guid showtimeId,
        CancellationToken ct = default)
    {
        var showTime = await (
            from st in dbContext.ShowTimes.AsNoTracking()
            where st.Id == showtimeId
            join m in dbContext.Movies on st.MovieId equals m.Id
            join s in dbContext.Screens on st.ScreenId equals s.Id
            join c in dbContext.Cinemas on st.CinemaId equals c.Id
            select new
            {
                st.Id,
                st.MovieId,
                MovieName = m.Name,
                MovieImageUrl = m.ImageUrl,
                MovieGenre = m.Genre,
                MovieDuration = m.Duration,
                ScreenId = s.Id,
                ScreenCode = s.Code,
                ScreenRowCount = s.RowCount,
                ScreenColumnCount = s.ColumnCount,
                ScreenSeatMap = s.SeatMap,
                ScreenType = s.Type,
                CinemaId = c.Id,
                CinemaName = c.Name,
                CinemaAddress = c.Address,
                st.StartAt,
                st.CreatedAt
            }
        ).FirstOrDefaultAsync(ct);

        if (showTime is null)
            return null;

        var seats = await dbContext.ShowTimeSeats
            .AsNoTracking()
            .Where(seat => seat.ShowTimeId == showtimeId)
            .OrderBy(seat => seat.Row)
            .ThenBy(seat => seat.Column)
            .Select(seat => new ShowTimeSeatDto(
                seat.Id,
                seat.SeatCode,
                seat.Row,
                seat.Column,
                seat.ColSpan,
                seat.SeatType,
                seat.Status,
                seat.Price,
                seat.LockedBy,
                seat.BookingId))
            .ToListAsync(ct);

        var availableSeatCount = seats.Count(seat => seat.Status == ShowTimeSeatStatus.Available);

        return new ShowTimeDetailDto(
            showTime.Id,
            showTime.MovieId,
            showTime.MovieName,
            showTime.MovieImageUrl,
            showTime.MovieGenre.ToString(),
            showTime.MovieDuration,
            showTime.ScreenId,
            showTime.ScreenCode,
            showTime.ScreenRowCount,
            showTime.ScreenColumnCount,
            showTime.CinemaId,
            showTime.CinemaName,
            showTime.CinemaAddress,
            showTime.ScreenSeatMap,
            showTime.StartAt,
            showTime.ScreenType,
            availableSeatCount,
            seats.Count,
            showTime.CreatedAt,
            seats
        );
    }

    public async Task<List<ShowTimeDto>> GetShowTimesAsync(
        Guid? cinemaId,
        Guid? movieId,
        Guid? screenId,
        DateOnly? showDate,
        CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        var showTimesQuery = dbContext.ShowTimes
            .AsNoTracking()
            .Where(st => st.MovieStartAt > now);

        if (cinemaId.HasValue)
        {
            showTimesQuery = showTimesQuery.Where(st => st.CinemaId == cinemaId.Value);
        }

        if (movieId.HasValue)
        {
            showTimesQuery = showTimesQuery.Where(st => st.MovieId == movieId.Value);
        }

        if (screenId.HasValue)
        {
            showTimesQuery = showTimesQuery.Where(st => st.ScreenId == screenId.Value);
        }

        if (showDate.HasValue)
        {
            showTimesQuery = showTimesQuery.Where(st => st.ShowDate == showDate.Value);
        }

        var query =
            from st in showTimesQuery
            join m in dbContext.Movies on st.MovieId equals m.Id
            join s in dbContext.Screens on st.ScreenId equals s.Id
            join c in dbContext.Cinemas on st.CinemaId equals c.Id
            orderby st.StartAt
            select new ShowTimeDto(
                st.Id,
                st.MovieId,
                m.Name,
                m.ImageUrl,
                m.Genre.ToString(),
                m.Duration,
                s.Id,
                s.Code,
                c.Id,
                c.Name,
                c.Address,
                st.ShowDate,
                st.StartAt,
                st.EndAt,
                s.Type,
                st.Seats.Count,
                st.Seats.Count(seat => seat.Status == ShowTimeSeatStatus.Available),
                st.CreatedAt
            );

        return await query.ToListAsync(ct);
    }
}