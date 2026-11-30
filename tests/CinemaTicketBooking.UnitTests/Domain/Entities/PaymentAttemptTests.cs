using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;
using CinemaTicketBooking.UnitTests.Common;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class PaymentAttemptTests
{
    private static (Booking Booking, PaymentAttempt Attempt) CreatePendingAttempt()
    {
        var now = DateTimeOffset.UtcNow;
        var showTime = TestDataFactory.CreateShowTime();
        var booking = Booking.Create(
            Guid.NewGuid(),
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
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateTimeOffset.UtcNow.AddDays(1));
        var seat = showTime.Seats.First();
        showTime.LockSeat(seat.Id, booking.UserId, now.AddMinutes(10));
        showTime.ExtendSeatLock(
            seat.Id,
            booking.UserId,
            booking.Id,
            now,
            now.AddMinutes(11));
        booking.AddTicket(seat);
        var transaction = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            now.AddMinutes(15),
            now);

        return (booking, transaction);
    }

    [Fact]
    public void Create_ShouldInitializeWithPendingStatus()
    {
        // Act
        var (booking, transaction) = CreatePendingAttempt();

        // Assert
        transaction.Should().NotBeNull();
        transaction.BookingId.Should().Be(booking.Id);
        transaction.Method.Should().Be(PaymentMethod.VnPay);
        transaction.Amount.Should().Be(booking.TotalPrice);
        transaction.Status.Should().Be(PaymentAttemptStatus.Pending);
        transaction.GatewayTransactionId.Should().BeNull();
        transaction.PaymentUrl.Should().BeNull();
        transaction.PaidAt.Should().BeNull();
        booking.PaymentDeadlineAt.Should().BeAfter(DateTimeOffset.UtcNow);
    }

    [Fact]
    public void AddPaymentAttempt_WhenAnotherAttemptIsPending_ShouldThrowDomainException()
    {
        var (booking, _) = CreatePendingAttempt();
        var now = DateTimeOffset.UtcNow;

        var act = () => booking.AddPaymentAttempt(
            PaymentMethod.Momo,
            now.AddMinutes(15),
            now);

        act.Should().Throw<DomainException>()
            .WithMessage("A payment attempt is already pending.");
    }

    [Fact]
    public void InitializeGateway_WhenPending_ShouldSetGatewayIdAndPaymentUrl()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();

        // Act
        booking.InitializePaymentAttempt(transaction.Id, "VNPAY-123456", "https://sandbox.vnpayment.vn/payment");

        // Assert
        transaction.GatewayTransactionId.Should().Be("VNPAY-123456");
        transaction.PaymentUrl.Should().Be("https://sandbox.vnpayment.vn/payment");
        transaction.Status.Should().Be(PaymentAttemptStatus.Pending);
    }

    [Fact]
    public void InitializeGateway_WhenAlreadyInitialized_ShouldThrowDomainException()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();
        booking.InitializePaymentAttempt(transaction.Id, "VNPAY-123", "https://url1");

        // Act
        var act = () => booking.InitializePaymentAttempt(transaction.Id, "VNPAY-456", "https://url2");

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Gateway has already been initialized.");
    }

    [Fact]
    public void MarkSuccess_WhenPending_ShouldSetStatusSuccessAndPaidAt()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();

        // Act
        booking.MarkPaymentAttemptSuccessful(transaction.Id);

        // Assert
        transaction.Status.Should().Be(PaymentAttemptStatus.Success);
        transaction.PaidAt.Should().NotBeNull();
        booking.BookingStatus.Should().Be(BookingStatus.Confirmed);
    }

    [Fact]
    public void MarkSuccess_WhenAlreadySuccess_ShouldBeIdempotent()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();
        booking.MarkPaymentAttemptSuccessful(transaction.Id);

        // Act
        var act = () => booking.MarkPaymentAttemptSuccessful(transaction.Id);

        // Assert
        act.Should().NotThrow();
        transaction.Status.Should().Be(PaymentAttemptStatus.Success);
    }

    [Fact]
    public void MarkSuccess_WhenFailedOrCancelled_ShouldThrowDomainException()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();
        booking.MarkPaymentAttemptFailed(transaction.Id, "Timeout");

        // Act
        var act = () => booking.MarkPaymentAttemptSuccessful(transaction.Id);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Only pending transaction can be marked as success.");
    }

    [Fact]
    public void MarkFailed_WhenPending_ShouldSetStatusFailedAndReason()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();

        // Act
        booking.MarkPaymentAttemptFailed(transaction.Id, "User cancelled payment on bank page");

        // Assert
        transaction.Status.Should().Be(PaymentAttemptStatus.Failed);
        transaction.FailureReason.Should().Be("User cancelled payment on bank page");
    }

    [Fact]
    public void CancelPendingPaymentAttempt_WhenPending_ShouldCancelAttemptWithoutChangingBooking()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();

        // Act
        booking.CancelPendingPaymentAttempt();

        // Assert
        transaction.Status.Should().Be(PaymentAttemptStatus.Cancelled);
        booking.BookingStatus.Should().Be(BookingStatus.Pending);
    }

    [Fact]
    public void CancelBooking_WhenAttemptIsPending_ShouldNotChangeAttemptStatus()
    {
        var (booking, transaction) = CreatePendingAttempt();

        booking.Cancel();

        booking.BookingStatus.Should().Be(BookingStatus.Cancelled);
        transaction.Status.Should().Be(PaymentAttemptStatus.Pending);
    }

    [Fact]
    public void Expire_WhenAttemptIsPending_ShouldNotChangeAttemptStatus()
    {
        var (booking, transaction) = CreatePendingAttempt();

        booking.Expire();

        booking.BookingStatus.Should().Be(BookingStatus.Expired);
        transaction.Status.Should().Be(PaymentAttemptStatus.Pending);
    }

    [Fact]
    public void MarkExpired_WhenPending_ShouldSetStatusExpired()
    {
        // Arrange
        var (booking, transaction) = CreatePendingAttempt();

        // Act
        booking.MarkPaymentAttemptExpired(transaction.Id, DateTimeOffset.UtcNow.AddMinutes(10));

        // Assert
        transaction.Status.Should().Be(PaymentAttemptStatus.Expired);
        booking.PaymentDeadlineAt.Should().BeAfter(DateTimeOffset.UtcNow);
    }
}
