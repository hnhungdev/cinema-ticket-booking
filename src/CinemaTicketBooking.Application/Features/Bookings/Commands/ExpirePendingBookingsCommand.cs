using CinemaTicketBooking.Application.Common.Options;

namespace CinemaTicketBooking.Application.Features.Bookings.Commands;

public sealed record ExpirePendingBookingsCommand : ICommand;

public class ExpirePendingBookingsCommandHandler(
    IUnitOfWork uow,
    BookingTimingOptions timingOptions)
    : ICommandHandler<ExpirePendingBookingsCommand>
{
    public async Task Handle(ExpirePendingBookingsCommand command, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var bookings = await uow.Bookings.GetPendingBookingsWithExpiredPaymentDeadlinesAsync(now, ct);
        if (bookings.Count == 0)
            return;

        var showTimeIds = bookings.Select(x => x.ShowTimeId).Distinct().ToList();
        var selectedSeatIds = bookings
            .SelectMany(x => x.BookingTickets)
            .Select(x => x.ShowTimeSeatId)
            .Distinct()
            .ToList();
        var showTimes = await uow.ShowTimes.GetByIdsWithSeatsAsync(showTimeIds, selectedSeatIds, ct);
        var showTimesById = showTimes.ToDictionary(x => x.Id);

        foreach (var booking in bookings)
        {
            showTimesById.TryGetValue(booking.ShowTimeId, out var showTime);
            var bookingSeatIds = booking.BookingTickets
                .Select(x => x.ShowTimeSeatId)
                .ToList();
            var pendingAttempt = booking.GetPendingPaymentAttempt();
            if (pendingAttempt is not null)
            {
                var retryExpiresAt = now.AddMinutes(timingOptions.PaymentSeatHoldMinutes);
                booking.MarkPaymentAttemptExpired(pendingAttempt.Id, retryExpiresAt);

                if (booking.BookingStatus == BookingStatus.Pending &&
                    showTime is not null &&
                    showTime.CanBooking &&
                showTime.AreSeatsReservedByBooking(
                    bookingSeatIds,
                    booking.UserId,
                    booking.Id,
                    now))
                {
                    foreach (var seatId in bookingSeatIds)
                    showTime.ExtendSeatLock(
                        seatId,
                        booking.UserId,
                        booking.Id,
                        now,
                        retryExpiresAt);
                }
                else
                {
                    booking.Expire();
                showTime?.ReleaseSeatsForBookingIfLocked(
                    bookingSeatIds,
                    booking.UserId,
                    booking.Id);
                }
            }
            else if (booking.ExpirePaymentRetryWindow(now))
            {
                showTime?.ReleaseSeatsForBookingIfLocked(
                bookingSeatIds,
                booking.UserId,
                booking.Id);
            }
        }

        await uow.SaveChangesAsync(ct);
    }
}
