using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class ShowTimeSeatTests
{
    private readonly Guid _showTimeId = Guid.NewGuid();
    private readonly Guid _seatId = Guid.NewGuid();

    private ShowTimeSeat CreateAvailableSeat(string code = "A1", decimal price = 80_000m, SeatType type = SeatType.Regular)
    {
        return ShowTimeSeat.Create(
            _showTimeId,
            _seatId,
            code,
            row: 1,
            column: 1,
            colSpan: 1,
            type,
            ShowTimeSeatStatus.Available,
            price);
    }

    [Fact]
    public void Lock_WhenAvailableAndValidDuration_ShouldLockSeatSuccessfully()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        // Act
        seat.Lock(userId, lockUntil);

        // Assert
        seat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        seat.LockedBy.Should().Be(userId);
        seat.LockedUntil.Should().Be(lockUntil);
    }

    [Fact]
    public void Lock_WhenUserIdIsEmpty_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        // Act
        var act = () => seat.Lock(Guid.Empty, lockUntil);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("User ID is required.");
    }

    [Fact]
    public void Lock_WhenLockUntilInPast_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(-1);

        // Act
        var act = () => seat.Lock(userId, lockUntil);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Lock expiration must be in the future.");
    }

    [Fact]
    public void Lock_WhenSeatNotAvailable_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();
        seat.Lock(user1, DateTimeOffset.UtcNow.AddMinutes(10));

        // Act
        var act = () => seat.Lock(user2, DateTimeOffset.UtcNow.AddMinutes(10));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is not available.");
    }

    [Fact]
    public void ExtendLock_WhenCalledByOwner_ShouldUpdateExpiration()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(userId, now.AddMinutes(5));
        var newExpiration = now.AddMinutes(15);

        // Act
        seat.ExtendLock(userId, Guid.NewGuid(), now, newExpiration);

        // Assert
        seat.LockedUntil.Should().Be(newExpiration);
    }

    [Fact]
    public void ExtendLock_WhenCalledByDifferentUser_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var ownerId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(ownerId, now.AddMinutes(5));

        // Act
        var act = () => seat.ExtendLock(Guid.NewGuid(), Guid.NewGuid(), now, now.AddMinutes(15));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is locked by another user.");
    }

    [Fact]
    public void Release_WithUserId_WhenOwnerCalls_ShouldResetToAvailable()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        seat.Lock(userId, DateTimeOffset.UtcNow.AddMinutes(10));

        // Act
        seat.Release(userId);

        // Assert
        seat.Status.Should().Be(ShowTimeSeatStatus.Available);
        seat.LockedBy.Should().BeNull();
        seat.LockedUntil.Should().BeNull();
    }

    [Fact]
    public void Release_WithUserId_WhenOtherUserCalls_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        seat.Lock(ownerId, DateTimeOffset.UtcNow.AddMinutes(10));

        // Act
        var act = () => seat.Release(otherUserId);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is not locked by the user.");
    }

    [Fact]
    public void ReleaseExpired_WhenLockExpired_ShouldResetToAvailable()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(5);
        seat.Lock(userId, lockUntil);

        // Act - now is after expiration
        var released = seat.ReleaseExpired(lockUntil.AddMinutes(1));

        // Assert
        released.Should().BeTrue();
        seat.Status.Should().Be(ShowTimeSeatStatus.Available);
        seat.LockedBy.Should().BeNull();
        seat.LockedUntil.Should().BeNull();
    }

    [Fact]
    public void ReleaseExpired_WhenBookingReservationExpires_ShouldClearBookingId()
    {
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var lockUntil = now.AddMinutes(5);
        seat.Lock(userId, now.AddMinutes(2));
        seat.ExtendLock(userId, bookingId, now, lockUntil);

        var released = seat.ReleaseExpired(lockUntil.AddSeconds(1));

        released.Should().BeTrue();
        seat.Status.Should().Be(ShowTimeSeatStatus.Available);
        seat.BookingId.Should().BeNull();
    }

    [Fact]
    public void ReleaseExpired_WhenLockNotExpired_ShouldRemainLocked()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var futureLock = now.AddMinutes(10);
        seat.Lock(userId, futureLock);

        // Act
        var released = seat.ReleaseExpired(now);

        // Assert
        released.Should().BeFalse();
        seat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        seat.LockedBy.Should().Be(userId);
        seat.LockedUntil.Should().Be(futureLock);
    }

    [Fact]
    public void TryReleaseIfLockedBy_WhenCalledByOwner_ShouldReleaseSeat()
    {
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        seat.Lock(userId, DateTimeOffset.UtcNow.AddMinutes(10));

        var released = seat.TryReleaseIfLockedBy(userId);

        released.Should().BeTrue();
        seat.Status.Should().Be(ShowTimeSeatStatus.Available);
        seat.LockedBy.Should().BeNull();
        seat.LockedUntil.Should().BeNull();
    }

    [Fact]
    public void TryReleaseIfLockedBy_WhenNotOwnedByUser_ShouldNotChangeSeat()
    {
        var seat = CreateAvailableSeat();
        var ownerId = Guid.NewGuid();
        seat.Lock(ownerId, DateTimeOffset.UtcNow.AddMinutes(10));

        var released = seat.TryReleaseIfLockedBy(Guid.NewGuid());

        released.Should().BeFalse();
        seat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        seat.LockedBy.Should().Be(ownerId);
    }

    [Fact]
    public void TryReleaseIfLockedBy_WhenReservedForBooking_ShouldNotReleaseSeat()
    {
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(userId, now.AddMinutes(5));
        seat.ExtendLock(userId, bookingId, now, now.AddMinutes(10));

        var released = seat.TryReleaseIfLockedBy(userId);

        released.Should().BeFalse();
        seat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        seat.BookingId.Should().Be(bookingId);
    }

    [Fact]
    public void ExtendLock_WhenSeatReservedForAnotherBooking_ShouldThrowDomainException()
    {
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var currentBookingId = Guid.NewGuid();
        seat.Lock(userId, now.AddMinutes(5));
        seat.ExtendLock(userId, currentBookingId, now, now.AddMinutes(10));

        var act = () => seat.ExtendLock(
            userId,
            Guid.NewGuid(),
            now,
            now.AddMinutes(15));

        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is reserved by another booking.");
    }

    [Fact]
    public void ExtendLock_WhenLockedBySameUserAndNotExpired_ShouldUpdateExpiration()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var newExpiration = now.AddMinutes(15);
        seat.Lock(userId, now.AddMinutes(10));

        // Act
        seat.ExtendLock(userId, Guid.NewGuid(), now, newExpiration);

        // Assert
        seat.LockedUntil.Should().Be(newExpiration);
    }

    [Fact]
    public void ExtendLock_WhenNotLocked_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        // Act
        var act = () => seat.ExtendLock(userId, Guid.NewGuid(), now, now.AddMinutes(10));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is no longer available.");
    }

    [Fact]
    public void ExtendLock_WhenLockedByAnotherUser_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(user1, now.AddMinutes(10));

        // Act
        var act = () => seat.ExtendLock(user2, Guid.NewGuid(), now, now.AddMinutes(15));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is locked by another user.");
    }

    [Fact]
    public void ExtendLock_WhenLockHasExpired_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(5);
        seat.Lock(userId, lockUntil);
        var now = lockUntil.AddMinutes(1);

        // Act - a new expiry cannot revive an expired lock
        var act = () => seat.ExtendLock(userId, Guid.NewGuid(), now, now.AddMinutes(10));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' lock has expired.");
    }

    [Fact]
    public void Sell_WhenLocked_ShouldMarkAsSoldAndAssignBookingId()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(userId, now.AddMinutes(10));
        seat.ExtendLock(userId, bookingId, now, now.AddMinutes(15));

        // Act
        seat.Sell(bookingId, userId, now);

        // Assert
        seat.Status.Should().Be(ShowTimeSeatStatus.Sold);
        seat.BookingId.Should().Be(bookingId);
        seat.LockedBy.Should().BeNull();
        seat.LockedUntil.Should().BeNull();
    }

    [Fact]
    public void Sell_WhenEmptyBookingId_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(userId, now.AddMinutes(10));
        seat.ExtendLock(userId, Guid.NewGuid(), now, now.AddMinutes(15));

        // Act
        var act = () => seat.Sell(Guid.Empty, userId, now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Booking ID is required.");
    }

    [Fact]
    public void Sell_WhenNotLocked_ShouldThrowDomainException()
    {
        // Arrange
        var seat = CreateAvailableSeat();
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var act = () => seat.Sell(bookingId, userId, DateTimeOffset.UtcNow);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is not locked.");
    }

    [Fact]
    public void ExtendLock_WhenNewExpirationIsNotLater_ShouldThrowDomainException()
    {
        var seat = CreateAvailableSeat();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        seat.Lock(userId, now.AddMinutes(10));

        var act = () => seat.ExtendLock(userId, Guid.NewGuid(), now, now.AddMinutes(5));

        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' lock can only be extended to a later time.");
    }

    [Fact]
    public void Sell_WhenLockedByAnotherUser_ShouldThrowDomainException()
    {
        var seat = CreateAvailableSeat();
        var ownerId = Guid.NewGuid();
        seat.Lock(ownerId, DateTimeOffset.UtcNow.AddMinutes(10));

        var act = () => seat.Sell(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{seat.SeatCode}' is not locked by this user.");
    }
}
