using CinemaTicketBooking.Application.Abstractions;
using CinemaTicketBooking.Application.Abstractions.Repositories;
using CinemaTicketBooking.Application.Features.Bookings.Commands;
using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.UnitTests.Common;
using Moq;
using CinemaTicketBooking.Application.Common.Options;

namespace CinemaTicketBooking.UnitTests.Application.Commands;

public class ExpirePendingBookingsCommandTests
{
    [Fact]
    public async Task Handle_WithMultipleExpiredPayments_LoadsRelatedEntitiesInBatches()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var firstSeat = showTime.Seats.First();
        var secondSeat = showTime.Seats.Skip(1).First();
        var firstUserId = Guid.NewGuid();
        var secondUserId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        showTime.LockSeat(firstSeat.Id, firstUserId, lockUntil);
        showTime.LockSeat(secondSeat.Id, secondUserId, lockUntil);

        var firstBooking = CreateBooking(showTime, firstSeat, firstUserId);
        var secondBooking = CreateBooking(showTime, secondSeat, secondUserId);
        var expiredAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        var attempts = new List<PaymentAttempt>
        {
            firstBooking.AddPaymentAttempt(PaymentMethod.VnPay, expiredAt, expiredAt.AddMinutes(-15)),
            secondBooking.AddPaymentAttempt(PaymentMethod.VnPay, expiredAt, expiredAt.AddMinutes(-15))
        };
        var bookings = new List<Booking> { firstBooking, secondBooking };

        var bookingRepository = new Mock<IBookingRepository>();
        bookingRepository
            .Setup(x => x.GetPendingBookingsWithExpiredPaymentDeadlinesAsync(
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(bookings);

        var showTimeRepository = new Mock<IShowTimeRepository>();
        showTimeRepository
            .Setup(x => x.GetByIdsWithSeatsAsync(
                It.Is<List<Guid>>(ids => ids.Count == 1 && ids[0] == showTime.Id),
                It.Is<List<Guid>>(ids => ids.Count == 2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([showTime]);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(x => x.Bookings).Returns(bookingRepository.Object);
        unitOfWork.SetupGet(x => x.ShowTimes).Returns(showTimeRepository.Object);
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new ExpirePendingBookingsCommandHandler(
            unitOfWork.Object,
            new BookingTimingOptions
            {
                PaymentExpirationMinutes = 15,
                PaymentSeatHoldMinutes = 16
            });

        await handler.Handle(new ExpirePendingBookingsCommand(), CancellationToken.None);

        attempts.Should().AllSatisfy(x => x.Status.Should().Be(PaymentAttemptStatus.Expired));
        bookings.Should().AllSatisfy(x => x.BookingStatus.Should().Be(BookingStatus.Pending));
        bookings.Should().AllSatisfy(x => x.PaymentDeadlineAt.Should().BeAfter(DateTimeOffset.UtcNow));
        showTime.Seats
            .Where(x => x.Id == firstSeat.Id || x.Id == secondSeat.Id)
            .Should()
            .AllSatisfy(x => x.Status.Should().Be(ShowTimeSeatStatus.Locked));

        bookingRepository.Verify(
            x => x.GetPendingBookingsWithExpiredPaymentDeadlinesAsync(
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        showTimeRepository.Verify(
            x => x.GetByIdsWithSeatsAsync(
                It.IsAny<List<Guid>>(),
                It.IsAny<List<Guid>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRetryWindowHasExpired_ExpiresBookingAndReleasesSeats()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var seat = showTime.Seats.First();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        showTime.LockSeat(seat.Id, userId, now.AddMinutes(10));

        var booking = CreateBooking(showTime, seat, userId);
        var attempt = booking.AddPaymentAttempt(PaymentMethod.VnPay, now.AddMinutes(-1), now.AddMinutes(-16));
        booking.MarkPaymentAttemptFailed(attempt.Id, "Declined");

        var bookingRepository = new Mock<IBookingRepository>();
        bookingRepository
            .Setup(x => x.GetPendingBookingsWithExpiredPaymentDeadlinesAsync(
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([booking]);

        var showTimeRepository = new Mock<IShowTimeRepository>();
        showTimeRepository
            .Setup(x => x.GetByIdsWithSeatsAsync(
                It.IsAny<List<Guid>>(),
                It.IsAny<List<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([showTime]);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(x => x.Bookings).Returns(bookingRepository.Object);
        unitOfWork.SetupGet(x => x.ShowTimes).Returns(showTimeRepository.Object);
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new ExpirePendingBookingsCommandHandler(
            unitOfWork.Object,
            new BookingTimingOptions
            {
                PaymentExpirationMinutes = 15,
                PaymentSeatHoldMinutes = 16
            });

        await handler.Handle(new ExpirePendingBookingsCommand(), CancellationToken.None);

        booking.BookingStatus.Should().Be(BookingStatus.Expired);
        booking.PaymentDeadlineAt.Should().BeNull();
        seat.Status.Should().Be(ShowTimeSeatStatus.Available);
        seat.LockedBy.Should().BeNull();
    }

    private static Booking CreateBooking(ShowTime showTime, ShowTimeSeat seat, Guid userId)
    {
        var booking = Booking.Create(
            userId,
            "Test User",
            "test@example.com",
            Guid.NewGuid(),
            "Test Movie",
            Guid.NewGuid(),
            "Test Cinema",
            Guid.NewGuid(),
            "Screen 1",
            ScreenType.TwoD,
            showTime.Id,
            showTime.ShowDate,
            showTime.StartAt);

        showTime.ExtendSeatLock(
            seat.Id,
            userId,
            booking.Id,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(11));
        booking.AddTicket(seat);
        return booking;
    }
}
