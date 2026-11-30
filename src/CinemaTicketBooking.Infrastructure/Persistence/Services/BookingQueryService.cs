using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Services;
using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class BookingQueryService : IBookingQueryService
{
    private readonly AppDbContext _dbContext;

    public BookingQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ShowTimeBookingDto>> GetBookingHistoryByShowTimeIdAsync(
        Guid showTimeId,
        CancellationToken ct = default)
    {
        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.ShowTimeId == showTimeId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new ShowTimeBookingDto
            {
                BookingId = b.Id,
                CustomerName = b.UserFullName,
                Email = b.UserEmail,
                FinalAmount = b.TotalPrice,
                CreatedAt = b.CreatedAt,
                Status = b.BookingStatus,
                SeatCodes = b.BookingTickets.Select(bt => bt.SeatCode).ToList()
            })
            .ToListAsync(ct);

        return bookings;
    }

    public async Task<PagedResult<BookingSummaryDto>> GetBookingHistoryByCustomerIdAsync(
        int pageNumber,
        int pageSize,
        Guid customerId,
        DateOnly? date,
        CancellationToken ct = default)
    {
        var query = _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == customerId);

        if (date.HasValue)
        {
            query = query.Where(b => b.ShowDate == date.Value);
        }

        return await query
            .OrderByDescending(b => b.CreatedAt)
            .ToPagedResultAsync(b => new BookingSummaryDto
            {
                BookingId = b.Id,
                BookingCode = b.BookingCode,
                CinemaName = b.CinemaName,
                ScreenCode = b.ScreenCode,
                MovieName = b.MovieName,
                ShowTimeDate = b.ShowDate,
                ShowTimeStartAt = b.StartTime,
                Status = b.BookingStatus,
                TotalAmount = b.TotalPrice,
                CreatedAt = b.CreatedAt
            }, pageNumber, pageSize, ct);
    }  

    public async Task<PagedResult<AdminBookingDto>> GetPagedBookingsAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        BookingStatus? status,
        Guid? cinemaId,
        DateOnly? date,
        CancellationToken ct = default)
    {
        var query = _dbContext.Bookings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var keyword = searchTerm.Trim();
            query = query.Where(b =>
                b.BookingCode.Contains(keyword) ||
                b.UserFullName.Contains(keyword) ||
                b.UserEmail.Contains(keyword) ||
                b.MovieName.Contains(keyword) ||
                b.CinemaName.Contains(keyword));
        }

        if (status.HasValue)
        {
            query = query.Where(b => b.BookingStatus == status.Value);
        }

        if (cinemaId.HasValue)
        {
            query = query.Where(b => b.CinemaId == cinemaId.Value);
        }

        if (date.HasValue)
        {
            query = query.Where(b => b.ShowDate == date.Value);
        }

        return await query
            .OrderByDescending(b => b.CreatedAt)
            .Select(CreateAdminBookingProjection())
            .ToPagedResultAsync(pageNumber, pageSize, ct);
    }

    public Task<AdminBookingDto?> GetAdminBookingByIdAsync(
        Guid bookingId,
        CancellationToken ct = default)
    {
        return _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(CreateAdminBookingProjection())
            .FirstOrDefaultAsync(ct);
    }

    public async Task<BookingDetailsDto?> GetBookingByIdAsync(
        Guid bookingId,
        Guid customerId,
        CancellationToken ct = default)
    {
        var booking = await _dbContext.Bookings
            .AsNoTracking()
            .Join(_dbContext.PaymentAttempts, b => b.Id, pt => pt.BookingId, (b, pt) => new { b, pt })
            .Where(x =>
                x.b.Id == bookingId &&
                x.b.UserId == customerId &&
                x.pt.BookingId == bookingId)
            .OrderByDescending(x => x.pt.CreatedAt)
            .Select(x => new BookingDetailsDto
            {
                BookingId = x.b.Id,
                BookingCode = x.b.BookingCode,
                CinemaName = x.b.CinemaName,
                ScreenCode = x.b.ScreenCode,
                MovieName = x.b.MovieName,
                ShowTimeDate = x.b.ShowDate,
                ShowTimeStartAt = x.b.StartTime,
                Status = x.b.BookingStatus,
                TotalAmount = x.b.TotalPrice,
                CreatedAt = x.b.CreatedAt,
                PaymentExpiresAt = x.b.PaymentDeadlineAt,
                CanRetryPayment = x.b.BookingStatus == BookingStatus.Pending
                    && x.b.PaymentDeadlineAt > DateTimeOffset.UtcNow
                    && !x.b.PaymentAttempts.Any(attempt => attempt.Status == PaymentAttemptStatus.Pending),
                CheckinQrCode = x.b.CheckInCode,
                PaymentStatus = x.pt.Status,
                PaymentUrl = x.pt.PaymentUrl ?? string.Empty,
                GatewayTransactionId = x.pt.GatewayTransactionId ?? string.Empty,

                Tickets = x.b.BookingTickets
                    .OrderBy(bt => bt.Row)
                    .ThenBy(bt => bt.Column)
                    .Select(bt => new BookingTicketDto(bt.SeatCode, bt.Price)).ToList(),

                Concessions = x.b.BookingConcessions
                    .Select(c => new BookingConcessionDto(
                        c.ConcessionName, 
                        c.UnitPrice, 
                        c.Quantity, 
                        c.UnitPrice * c.Quantity))
                        .ToList()
            })
            .FirstOrDefaultAsync(ct);

        return booking; 
    }

    private System.Linq.Expressions.Expression<Func<Booking, AdminBookingDto>>
        CreateAdminBookingProjection()
    {
        return b => new AdminBookingDto(
            b.Id,
            b.BookingCode,
            b.CheckInCode ?? string.Empty,
            b.UserFullName,
            b.UserEmail,
            _dbContext.Users
                .Where(user => user.Id == b.UserId)
                .Select(user => user.PhoneNumber)
                .FirstOrDefault() ?? string.Empty,
            b.MovieName,
            _dbContext.Movies
                .Where(movie => movie.Id == b.MovieId)
                .Select(movie => movie.ImageUrl)
                .FirstOrDefault() ?? string.Empty,
            b.CinemaId,
            b.CinemaName,
            b.ScreenCode,
            b.ScreenType,
            b.ShowDate,
            b.StartTime,
            b.BookingStatus,
            b.TotalPrice,
            b.CreatedAt,
            b.BookingTickets
                .OrderBy(ticket => ticket.Row)
                .ThenBy(ticket => ticket.Column)
                .Select(ticket => new BookingTicketDto(ticket.SeatCode, ticket.Price))
                .ToList(),
            b.BookingConcessions
                .Select(concession => new BookingConcessionDto(
                    concession.ConcessionName,
                    concession.UnitPrice,
                    concession.Quantity,
                    concession.TotalPrice))
                .ToList());
    }
}