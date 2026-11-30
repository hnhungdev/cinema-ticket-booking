using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;
using CinemaTicketBooking.UnitTests.Common;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class BookingTests
{
    private Booking CreateDefaultBooking(Guid? showTimeId = null)
    {
        return Booking.Create(
            userId: Guid.NewGuid(),
            userFullName: "John Doe",
            userEmail: "john@example.com",
            movieId: Guid.NewGuid(),
            movieName: "Inception",
            cinemaId: Guid.NewGuid(),
            cinemaName: "Cinema Central",
            screenId: Guid.NewGuid(),
            screenCode: "SCREEN-01",
            screenType: ScreenType.TwoD,
            showTimeId: showTimeId ?? Guid.NewGuid(),
            showDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            startTime: DateTimeOffset.UtcNow.AddDays(1));
    }

    [Fact]
    public void Create_ShouldInitializeBookingWithPendingStatusAndBookingCode()
    {
        // Act
        var booking = CreateDefaultBooking();

        // Assert
        booking.Should().NotBeNull();
        booking.BookingStatus.Should().Be(BookingStatus.Pending);
        booking.BookingCode.Should().StartWith("BK");
        booking.TicketCount.Should().Be(0);
        booking.TicketTotalPrice.Should().Be(0m);
        booking.ConcessionTotalPrice.Should().Be(0m);
        booking.TotalPrice.Should().Be(0m);
        booking.ConfirmedAt.Should().BeNull();
        booking.CheckInCode.Should().BeNull();
    }

    [Fact]
    public void GenerateBookingCode_ShouldIncludeRandomSuffixAndAvoidTimestampCollisions()
    {
        var codes = Enumerable.Range(0, 64)
            .Select(_ => Booking.GenerateBookingCode())
            .ToArray();

        codes.Distinct().Should().HaveCount(codes.Length);
        codes.Should().OnlyContain(code => code.StartsWith("BK") && code.Length == 27);
    }

    [Fact]
    public void AddTicket_WhenValid_ShouldIncreaseTicketCountAndRecalculateTotals()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        var showTime = TestDataFactory.CreateShowTime();
        booking = CreateDefaultBooking(showTime.Id);
        var seat1 = showTime.Seats.First();
        var seat2 = showTime.Seats.Skip(1).First();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);
        showTime.LockSeat(seat1.Id, booking.UserId, lockUntil);
        showTime.LockSeat(seat2.Id, booking.UserId, lockUntil);
        ReserveSeatForBooking(showTime, booking, seat1);
        ReserveSeatForBooking(showTime, booking, seat2);

        // Act
        booking.AddTicket(seat1);
        booking.AddTicket(seat2);

        // Assert
        booking.TicketCount.Should().Be(2);
        booking.BookingTickets.Should().HaveCount(2);
        booking.TicketTotalPrice.Should().Be(seat1.Price + seat2.Price);
        booking.TotalPrice.Should().Be(seat1.Price + seat2.Price);
    }

    [Fact]
    public void AddTicket_WhenDuplicateSeat_ShouldThrowDomainException()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        var showTime = TestDataFactory.CreateShowTime();
        booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));
        ReserveSeatForBooking(showTime, booking, seat);
        booking.AddTicket(seat);

        // Act
        var act = () => booking.AddTicket(seat);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat {seat.SeatCode} already exists.");
    }

    [Fact]
    public void AddConcession_WhenValid_ShouldIncreaseConcessionTotalAndTotalPrice()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        var popcorn = TestDataFactory.CreateConcession("Popcorn", 60_000m);
        var soda = TestDataFactory.CreateConcession("Soda", 30_000m);

        // Act
        booking.AddConcession(popcorn, quantity: 2);
        booking.AddConcession(soda, quantity: 1);

        // Assert
        booking.BookingConcessions.Should().HaveCount(2);
        booking.ConcessionTotalPrice.Should().Be(60_000m * 2 + 30_000m * 1);
        booking.TotalPrice.Should().Be(150_000m);
    }

    [Fact]
    public void AddConcession_WhenInactive_ShouldThrowDomainException()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        var popcorn = TestDataFactory.CreateConcession("Popcorn", 60_000m);
        popcorn.Deactivate();

        // Act
        var act = () => booking.AddConcession(popcorn, 1);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Concession is not available.");
    }

    [Fact]
    public void AddConcession_WhenQuantityZeroOrNegative_ShouldThrowDomainException()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        var popcorn = TestDataFactory.CreateConcession();

        // Act
        var act = () => booking.AddConcession(popcorn, 0);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Quantity must be greater than zero.");
    }

    [Fact]
    public void AddConcession_WhenAlreadyAdded_ShouldThrowDomainException()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        var popcorn = TestDataFactory.CreateConcession();
        booking.AddConcession(popcorn, 1);

        // Act
        var act = () => booking.AddConcession(popcorn, 2);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Concession already added.");
    }

    [Fact]
    public void Confirm_WhenStatusIsPending_ShouldSetConfirmedAndCheckInCode()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));
        ReserveSeatForBooking(showTime, booking, seat);
        booking.AddTicket(seat);
        var attempt = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            DateTimeOffset.UtcNow.AddMinutes(15));
        booking.MarkPaymentAttemptSuccessful(attempt.Id);

        // Assert
        booking.BookingStatus.Should().Be(BookingStatus.Confirmed);
        booking.ConfirmedAt.Should().NotBeNull();
        booking.CheckInCode.Should().NotBeNullOrWhiteSpace();
        booking.CheckInCode!.Length.Should().Be(10);
    }

    [Fact]
    public void Confirm_WhenStatusNotPending_ShouldThrowDomainException()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));
        ReserveSeatForBooking(showTime, booking, seat);
        booking.AddTicket(seat);
        var attempt = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            DateTimeOffset.UtcNow.AddMinutes(15));
        booking.MarkPaymentAttemptSuccessful(attempt.Id);

        // Act
        var act = () => booking.Confirm();

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Booking is not pending.");
    }

    [Fact]
    public void Confirm_WhenNoSuccessfulPaymentAttempt_ShouldThrowDomainException()
    {
        var booking = CreateDefaultBooking();

        var act = () => booking.Confirm();

        act.Should().Throw<DomainException>()
            .WithMessage("Booking must have a successful payment attempt before confirmation.");
    }

    [Fact]
    public void CheckIn_WhenStatusIsConfirmed_ShouldTransitionToCheckedIn()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));
        ReserveSeatForBooking(showTime, booking, seat);
        booking.AddTicket(seat);
        var attempt = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            DateTimeOffset.UtcNow.AddMinutes(15));
        booking.MarkPaymentAttemptSuccessful(attempt.Id);

        // Act
        booking.CheckIn();

        // Assert
        booking.BookingStatus.Should().Be(BookingStatus.CheckedIn);
    }

    [Fact]
    public void CheckIn_WhenStatusNotConfirmed_ShouldThrowDomainException()
    {
        // Arrange
        var booking = CreateDefaultBooking(); // Still Pending

        // Act
        var act = () => booking.CheckIn();

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Booking is not confirmed.");
    }

    [Fact]
    public void Cancel_WhenPending_ShouldSetStatusToCancelled()
    {
        // Arrange
        var booking = CreateDefaultBooking();

        // Act
        booking.Cancel();

        // Assert
        booking.BookingStatus.Should().Be(BookingStatus.Cancelled);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ShouldBeIdempotent()
    {
        // Arrange
        var booking = CreateDefaultBooking();
        booking.Cancel();

        // Act
        var act = () => booking.Cancel();

        // Assert
        act.Should().NotThrow();
        booking.BookingStatus.Should().Be(BookingStatus.Cancelled);
    }

    [Theory]
    [InlineData(true)]  // Confirmed
    [InlineData(false)] // CheckedIn
    public void Cancel_WhenConfirmedOrCheckedIn_ShouldThrowDomainException(bool confirmedOnly)
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));
        ReserveSeatForBooking(showTime, booking, seat);
        booking.AddTicket(seat);
        var attempt = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            DateTimeOffset.UtcNow.AddMinutes(15));
        booking.MarkPaymentAttemptSuccessful(attempt.Id);
        if (!confirmedOnly)
        {
            booking.CheckIn();
        }

        // Act
        var act = () => booking.Cancel();

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Confirmed or checked-in booking cannot be cancelled.");
    }

    [Fact]
    public void Create_WhenRequiredIdIsEmpty_ShouldThrowDomainException()
    {
        var act = () => Booking.Create(
            Guid.Empty, "John Doe", "john@example.com",
            Guid.NewGuid(), "Movie", Guid.NewGuid(), "Cinema",
            Guid.NewGuid(), "Screen", ScreenType.TwoD,
            Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow),
            DateTimeOffset.UtcNow.AddDays(1));

        act.Should().Throw<DomainException>()
            .WithMessage("User ID is required.");
    }

    [Fact]
    public void AddTicket_WhenSeatBelongsToDifferentShowTime_ShouldThrowDomainException()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(Guid.NewGuid());
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));

        var act = () => booking.AddTicket(seat);

        act.Should().Throw<DomainException>()
            .WithMessage("Seat does not belong to this showtime.");
    }

    [Fact]
    public void AddTicket_WhenSeatIsNotReservedForBooking_ShouldThrowDomainException()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(
            seat.Id,
            booking.UserId,
            DateTimeOffset.UtcNow.AddMinutes(10));

        var act = () => booking.AddTicket(seat);

        act.Should().Throw<DomainException>()
            .WithMessage($"Seat {seat.SeatCode} is not reserved for this booking.");
    }

    [Fact]
    public void AddConcession_WhenBookingIsConfirmed_ShouldThrowDomainException()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var booking = CreateDefaultBooking(showTime.Id);
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, DateTimeOffset.UtcNow.AddMinutes(10));
        ReserveSeatForBooking(showTime, booking, seat);
        booking.AddTicket(seat);
        var attempt = booking.AddPaymentAttempt(PaymentMethod.VnPay, DateTimeOffset.UtcNow.AddMinutes(15));
        booking.MarkPaymentAttemptSuccessful(attempt.Id);

        var act = () => booking.AddConcession(TestDataFactory.CreateConcession(), 1);

        act.Should().Throw<DomainException>()
            .WithMessage("Items can only be added to a pending booking.");
    }

    private static void ReserveSeatForBooking(
        ShowTime showTime,
        Booking booking,
        ShowTimeSeat seat)
    {
        var now = DateTimeOffset.UtcNow;
        showTime.ExtendSeatLock(
            seat.Id,
            booking.UserId,
            booking.Id,
            now,
            now.AddMinutes(15));
    }
}
