using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Events;
using CinemaTicketBooking.Domain.Exceptions;
using CinemaTicketBooking.UnitTests.Common;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class ShowTimeTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldCreateShowTimeAndGenerateSeats()
    {
        // Arrange
        var movie = TestDataFactory.CreateMovie(duration: 120);
        var screen = TestDataFactory.CreateScreen();
        var startAt = DateTimeOffset.UtcNow.AddDays(2);
        var policies = TestDataFactory.CreatePricingPolicies(screen.CinemaId);

        // Act
        var showTime = ShowTime.Create(movie, screen, startAt, policies);

        // Assert
        showTime.Should().NotBeNull();
        showTime.MovieId.Should().Be(movie.Id);
        showTime.ScreenId.Should().Be(screen.Id);
        showTime.CinemaId.Should().Be(screen.CinemaId);
        showTime.StartAt.Should().Be(startAt);
        showTime.MovieStartAt.Should().Be(startAt.Add(ShowTime.PreShowBuffer));
        showTime.MovieEndAt.Should().Be(showTime.MovieStartAt.AddMinutes(120));
        showTime.EndAt.Should().Be(showTime.MovieEndAt.Add(ShowTime.CleanupBuffer));
        showTime.Seats.Should().HaveCount(screen.Seats.Count);
        showTime.Seats.Should().AllSatisfy(s => s.Status.Should().Be(ShowTimeSeatStatus.Available));
    }

    [Fact]
    public void Create_WhenStartAtInPast_ShouldThrowDomainException()
    {
        // Arrange
        var movie = TestDataFactory.CreateMovie();
        var screen = TestDataFactory.CreateScreen();
        var startAt = DateTimeOffset.UtcNow.AddMinutes(-10);
        var policies = TestDataFactory.CreatePricingPolicies(screen.CinemaId);

        // Act
        var act = () => ShowTime.Create(movie, screen, startAt, policies);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*must start in the future*");
    }

    [Fact]
    public void Create_WhenStartAtBeforeMovieReleaseDate_ShouldThrowDomainException()
    {
        // Arrange
        var releaseDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
        var movie = TestDataFactory.CreateMovie(releaseDate: releaseDate);
        var screen = TestDataFactory.CreateScreen();
        var startAt = DateTimeOffset.UtcNow.AddDays(5); // Before release
        var policies = TestDataFactory.CreatePricingPolicies(screen.CinemaId);

        // Act
        var act = () => ShowTime.Create(movie, screen, startAt, policies);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*cannot start before the movie's release date*");
    }

    [Fact]
    public void Create_WhenStartAtAfterMovieEndDate_ShouldThrowDomainException()
    {
        // Arrange
        var releaseDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
        var endDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var movie = TestDataFactory.CreateMovie(releaseDate: releaseDate, endDate: endDate);
        var screen = TestDataFactory.CreateScreen();
        var startAt = DateTimeOffset.UtcNow.AddDays(10); // After end date
        var policies = TestDataFactory.CreatePricingPolicies(screen.CinemaId);

        // Act
        var act = () => ShowTime.Create(movie, screen, startAt, policies);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*cannot start after the movie's end date*");
    }

    [Fact]
    public void Create_WhenScreenIsInactive_ShouldThrowDomainException()
    {
        // Arrange
        var movie = TestDataFactory.CreateMovie();
        var screen = TestDataFactory.CreateScreen();
        screen.Deactivate();
        var startAt = DateTimeOffset.UtcNow.AddDays(2);
        var policies = TestDataFactory.CreatePricingPolicies(screen.CinemaId);

        // Act
        var act = () => ShowTime.Create(movie, screen, startAt, policies);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Screen '{screen.Code}' is inactive.");
    }

    [Fact]
    public void Create_WhenPricingPolicyMissingForSeatType_ShouldThrowDomainException()
    {
        // Arrange
        var movie = TestDataFactory.CreateMovie();
        var screen = TestDataFactory.CreateScreen(); // Has Regular and VIP seats
        var startAt = DateTimeOffset.UtcNow.AddDays(2);
        // Only provide Regular policy, omitting VIP
        var policies = new List<PricingPolicy>();

        // Act
        var act = () => ShowTime.Create(movie, screen, startAt, policies);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Pricing policy not found*");
    }

    [Fact]
    public void LockSeat_WhenSeatIsAvailable_ShouldLockAndRaiseDomainEvent()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var seat = showTime.Seats.First();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        // Act
        showTime.LockSeat(seat.Id, userId, lockUntil);

        // Assert
        seat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        seat.LockedBy.Should().Be(userId);
        seat.LockedUntil.Should().Be(lockUntil);

        showTime.Events.OfType<ShowTimeSeatStatusChangedEvent>().Should().ContainSingle(ev =>
            ev.SeatId == seat.Id &&
            ev.Status == ShowTimeSeatStatus.Locked &&
            ev.LockedBy == userId);
    }

    [Fact]
    public void LockSeat_WhenSeatDoesNotExist_ShouldThrowDomainException()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var nonExistentSeatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        // Act
        var act = () => showTime.LockSeat(nonExistentSeatId, userId, lockUntil);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat '{nonExistentSeatId}' was not found.");
    }

    [Fact]
    public void LockSeats_BatchLock_ShouldLockAllRequestedSeats()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var seatIds = showTime.Seats.Take(3).Select(s => s.Id).ToList();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        // Act
        showTime.LockSeats(seatIds, userId, lockUntil);

        // Assert
        var lockedSeats = showTime.Seats.Where(s => seatIds.Contains(s.Id)).ToList();
        lockedSeats.Should().HaveCount(3);
        lockedSeats.Should().AllSatisfy(s =>
        {
            s.Status.Should().Be(ShowTimeSeatStatus.Locked);
            s.LockedBy.Should().Be(userId);
        });
    }

    [Fact]
    public void ExtendSeatLock_WhenLockedByUser_ShouldUpdateLockUntil()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var seat = showTime.Seats.First();
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var originalLockUntil = now.AddMinutes(5);
        showTime.LockSeat(seat.Id, userId, originalLockUntil);

        var extendedLockUntil = now.AddMinutes(15);

        // Act
        var bookingId = Guid.NewGuid();
        showTime.ExtendSeatLock(seat.Id, userId, bookingId, now, extendedLockUntil);

        // Assert
        seat.LockedUntil.Should().Be(extendedLockUntil);
        seat.BookingId.Should().Be(bookingId);
        showTime.Events.OfType<ShowTimeSeatStatusChangedEvent>()
            .Last()
            .BookingId.Should()
            .Be(bookingId);
    }

    [Fact]
    public void ReleaseSeat_WhenLockedByUser_ShouldMakeSeatAvailableAndRaiseEvent()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var seat = showTime.Seats.First();
        var userId = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);
        showTime.LockSeat(seat.Id, userId, lockUntil);
        showTime.ClearDomainEvents();

        // Act
        showTime.ReleaseSeat(seat.Id, userId);

        // Assert
        seat.Status.Should().Be(ShowTimeSeatStatus.Available);
        seat.LockedBy.Should().BeNull();
        seat.LockedUntil.Should().BeNull();

        showTime.Events.OfType<ShowTimeSeatStatusChangedEvent>().Should().ContainSingle(ev =>
            ev.SeatId == seat.Id &&
            ev.Status == ShowTimeSeatStatus.Available &&
            ev.LockedBy == null);
    }

    [Fact]
    public void ReleaseSeatsIfLocked_ShouldOnlyReleaseSeatsLockedBySpecifiedUser()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();
        var lockUntil = DateTimeOffset.UtcNow.AddMinutes(10);

        var seats = showTime.Seats.Take(3).ToList();
        showTime.LockSeat(seats[0].Id, user1, lockUntil);
        showTime.LockSeat(seats[1].Id, user2, lockUntil);
        // seats[2] remains Available

        var targetSeatIds = seats.Select(s => s.Id).ToList();
        showTime.ClearDomainEvents();

        // Act - User1 attempts to release all 3
        showTime.ReleaseSeatsIfLocked(targetSeatIds, user1);

        // Assert
        seats[0].Status.Should().Be(ShowTimeSeatStatus.Available); // Released
        seats[1].Status.Should().Be(ShowTimeSeatStatus.Locked);    // Still locked by user2
        seats[2].Status.Should().Be(ShowTimeSeatStatus.Available); // Still available
        showTime.Events.OfType<ShowTimeSeatStatusChangedEvent>().Should().ContainSingle(ev =>
            ev.SeatId == seats[0].Id &&
            ev.Status == ShowTimeSeatStatus.Available);
    }

    [Fact]
    public void ReleaseSeatsIfLocked_WhenSeatIsReservedForBooking_ShouldNotReleaseIt()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var seat = showTime.Seats.First();
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        showTime.LockSeat(seat.Id, userId, now.AddMinutes(5));
        showTime.ExtendSeatLock(seat.Id, userId, bookingId, now, now.AddMinutes(10));

        showTime.ReleaseSeatsIfLocked([seat.Id], userId);

        seat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        seat.BookingId.Should().Be(bookingId);
    }

    [Fact]
    public void ReleaseExpiredSeats_ShouldReleaseOnlySeatsWithExpiredLocks()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var user = Guid.NewGuid();

        var seats = showTime.Seats.Take(3).ToList();
        var lock1 = DateTimeOffset.UtcNow.AddMinutes(5);
        var lock2 = DateTimeOffset.UtcNow.AddMinutes(15);
        showTime.LockSeat(seats[0].Id, user, lock1);
        showTime.LockSeat(seats[1].Id, user, lock2);
        // seats[2] is Available

        showTime.ClearDomainEvents();

        // Act - evaluated at time between lock1 and lock2
        var checkTime = lock1.AddMinutes(1);
        showTime.ReleaseExpiredSeats(checkTime);

        // Assert
        seats[0].Status.Should().Be(ShowTimeSeatStatus.Available);
        seats[1].Status.Should().Be(ShowTimeSeatStatus.Locked);
        seats[2].Status.Should().Be(ShowTimeSeatStatus.Available);

        showTime.Events.OfType<ShowTimeSeatStatusChangedEvent>().Should().ContainSingle(ev =>
            ev.SeatId == seats[0].Id &&
            ev.Status == ShowTimeSeatStatus.Available);
    }

    [Fact]
    public void MarkSeatsAsSold_WhenSeatsAreLocked_ShouldSetSoldAndBookingId()
    {
        // Arrange
        var showTime = TestDataFactory.CreateShowTime();
        var user = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var seat = showTime.Seats.First();
        var now = DateTimeOffset.UtcNow;
        showTime.LockSeat(seat.Id, user, now.AddMinutes(5));
        showTime.ExtendSeatLock(seat.Id, user, bookingId, now, now.AddMinutes(10));
        showTime.ClearDomainEvents();

        // Act
        showTime.MarkSeatsAsSold(bookingId, user, [seat.Id]);

        // Assert
        seat.Status.Should().Be(ShowTimeSeatStatus.Sold);
        seat.BookingId.Should().Be(bookingId);
        seat.LockedBy.Should().BeNull();
        seat.LockedUntil.Should().BeNull();

        showTime.Events.OfType<ShowTimeSeatStatusChangedEvent>().Should().ContainSingle(ev =>
            ev.SeatId == seat.Id &&
            ev.Status == ShowTimeSeatStatus.Sold);
    }

    [Fact]
    public void LockSeats_WhenOneSeatIsUnavailable_ShouldLockNoSeats()
    {
        var showTime = TestDataFactory.CreateShowTime();
        var seats = showTime.Seats.Take(2).ToList();
        var userId = Guid.NewGuid();
        showTime.LockSeat(seats[1].Id, Guid.NewGuid(), DateTimeOffset.UtcNow.AddMinutes(10));

        var act = () => showTime.LockSeats(
            seats.Select(x => x.Id),
            userId,
            DateTimeOffset.UtcNow.AddMinutes(10));

        act.Should().Throw<DomainException>();
        seats[0].Status.Should().Be(ShowTimeSeatStatus.Available);
        seats[1].Status.Should().Be(ShowTimeSeatStatus.Locked);
    }

    [Fact]
    public void Create_WithPricingPolicyFromDifferentCinema_ShouldThrowDomainException()
    {
        var movie = TestDataFactory.CreateMovie();
        var screen = TestDataFactory.CreateScreen();
        var wrongCinemaPolicies = TestDataFactory.CreatePricingPolicies(Guid.NewGuid());

        var act = () => ShowTime.Create(
            movie,
            screen,
            DateTimeOffset.UtcNow.AddDays(2),
            wrongCinemaPolicies);

        act.Should().Throw<DomainException>()
            .WithMessage("*Pricing policy not found*");
    }
}
