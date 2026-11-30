using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence;

public class BookingRepository(AppDbContext db) : BaseRepository<Booking>(db), IBookingRepository
{
    public async Task<Booking?> GetByIdWithTicketsAsync(Guid bookingId, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(x => x.BookingTickets)
            .Include(x => x.PaymentAttempts)
            .FirstOrDefaultAsync(x => x.Id == bookingId, ct);
    }

    public async Task<Booking?> GetByIdWithTicketsAndConcessionsAsync(Guid bookingId, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(x => x.BookingTickets)
            .Include(x => x.BookingConcessions)
            .Include(x => x.PaymentAttempts)
            .FirstOrDefaultAsync(x => x.Id == bookingId, ct);
    }

    public async Task<Booking?> GetByGatewayTransactionIdAsync(
        string gatewayTransactionId,
        CancellationToken ct = default)
    {
        return await _dbSet
            .Include(x => x.BookingTickets)
            .Include(x => x.PaymentAttempts)
            .FirstOrDefaultAsync(
                booking => booking.PaymentAttempts.Any(
                    attempt => attempt.GatewayTransactionId == gatewayTransactionId),
                ct);
    }

    public async Task<List<Booking>> GetPendingBookingsWithExpiredPaymentDeadlinesAsync(
        DateTimeOffset now,
        CancellationToken ct = default)
    {
        return await _dbSet
            .Where(booking => booking.BookingStatus == BookingStatus.Pending
                && booking.PaymentDeadlineAt != null
                && booking.PaymentDeadlineAt <= now)
            .Include(booking => booking.BookingTickets)
            .Include(booking => booking.PaymentAttempts)
            .ToListAsync(ct);
    }

    public async Task<Booking?> GetByCheckInCodeAsync(string code, CancellationToken ct = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(
                x => x.CheckInCode == code, ct);
    }

    public async Task<bool> ExistsByShowTimeIdAsync(Guid showTimeId, CancellationToken ct = default)
    {
        return await _dbSet.AnyAsync(x => x.ShowTimeId == showTimeId, ct);
    }
}
