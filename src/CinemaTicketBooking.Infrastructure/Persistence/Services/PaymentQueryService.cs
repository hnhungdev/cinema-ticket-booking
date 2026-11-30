using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class PaymentQueryService(AppDbContext dbContext) : IPaymentQueryService
{
    public async Task<PaymentResultDto?> GetPaymentResultAsync(
        string gatewayTransactionId,
        Guid customerId,
        CancellationToken ct = default)
    {
        var data = await dbContext.Bookings
                .AsNoTracking()
            .Join(dbContext.PaymentAttempts, b => b.Id, pt => pt.BookingId, (b, pt) => new { b, pt })
            .Where(x =>
                x.pt.GatewayTransactionId == gatewayTransactionId &&
                x.b.UserId == customerId)
            .Select(x => new PaymentResultDto
            {
                BookingId = x.b.Id,
                PaymentTransactionId = x.pt.Id,
                BookingStatus = x.b.BookingStatus,
                PaymentStatus = x.pt.Status,
                CanRetry = x.b.BookingStatus == BookingStatus.Pending
                    && x.b.PaymentDeadlineAt > DateTimeOffset.UtcNow
                    && !x.b.PaymentAttempts.Any(attempt => attempt.Status == PaymentAttemptStatus.Pending),
                MovieName = x.b.MovieName,
                CinemaName = x.b.CinemaName,
                ShowDate = x.b.ShowDate,
                StartTime = x.b.StartTime,
                ScreenCode = x.b.ScreenCode,
                Seats = x.b.BookingTickets.Select(bt => bt.SeatCode).ToList(),
                TotalPrice = x.b.TotalPrice,
                CheckInCode = x.b.CheckInCode
            }).FirstOrDefaultAsync(ct);

        return data;
    }
}