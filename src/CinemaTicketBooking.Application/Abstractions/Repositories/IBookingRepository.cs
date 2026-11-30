using CinemaTicketBooking.Domain.Entities;

namespace CinemaTicketBooking.Application.Abstractions.Repositories;

public interface IBookingRepository : IRepository<Booking>
{
    Task<Booking?> GetByIdWithTicketsAsync(Guid bookingId, CancellationToken ct = default);

    Task<Booking?> GetByIdWithTicketsAndConcessionsAsync(Guid bookingId, CancellationToken ct = default);

    Task<Booking?> GetByGatewayTransactionIdAsync(string gatewayTransactionId, CancellationToken ct = default);

    Task<List<Booking>> GetPendingBookingsWithExpiredPaymentDeadlinesAsync(
        DateTimeOffset now,
        CancellationToken ct = default);

    Task<Booking?> GetByCheckInCodeAsync(string code, CancellationToken ct = default);

    Task<bool> ExistsByShowTimeIdAsync(Guid showTimeId, CancellationToken ct = default);
}
