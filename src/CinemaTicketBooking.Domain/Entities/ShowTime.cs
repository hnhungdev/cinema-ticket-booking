using CinemaTicketBooking.Domain.Events;
using CinemaTicketBooking.Domain.Services;

namespace CinemaTicketBooking.Domain.Entities;

public class ShowTime : AggregateRoot
{
    public Guid CinemaId { get; private set; }

    public Guid MovieId { get; private set; }

    public Guid ScreenId { get; private set; }

    public DateOnly ShowDate { get; private set; }

    public DateTimeOffset StartAt { get; private set; }

    public DateTimeOffset MovieStartAt { get; private set; }

    public DateTimeOffset MovieEndAt { get; private set; }

    public DateTimeOffset EndAt { get; private set; }

    private readonly List<ShowTimeSeat> _seats = [];

    public IReadOnlyCollection<ShowTimeSeat> Seats => _seats.AsReadOnly();

    public static readonly TimeSpan PreShowBuffer =
        TimeSpan.FromMinutes(5);

    public static readonly TimeSpan CleanupBuffer =
        TimeSpan.FromMinutes(15);

    public static ShowTime Create(
        Movie movie,
        Screen screen,
        DateTimeOffset startAt,
        IReadOnlyCollection<PricingPolicy> pricingPolicies)
    {
        if (startAt <= DateTimeOffset.UtcNow)
            throw new DomainException("Showtime must start in the future.");

        var showDate = DateOnly.FromDateTime(startAt.Date);

        if (showDate < movie.ReleaseDate)
            throw new DomainException("Showtime cannot start before the movie's release date.");

        if (movie.EndDate.HasValue && showDate > movie.EndDate.Value)
            throw new DomainException("Showtime cannot start after the movie's end date.");

        if (!screen.IsActive)
            throw new DomainException($"Screen '{screen.Code}' is inactive.");

        var movieStartAt = startAt.Add(PreShowBuffer);
        var movieEndAt = movieStartAt.AddMinutes(movie.Duration);

        var showTime = new ShowTime
        {
            CinemaId = screen.CinemaId,
            MovieId = movie.Id,
            ScreenId = screen.Id,
            ShowDate = showDate,
            StartAt = startAt,
            MovieStartAt = movieStartAt,
            MovieEndAt = movieEndAt,
            EndAt = movieEndAt.Add(CleanupBuffer),
        };

        showTime.GenerateSeats(screen, pricingPolicies);

        return showTime;
    }

    public bool IsUpcoming =>
        DateTimeOffset.UtcNow < StartAt;

    public bool CanBooking =>
        DateTimeOffset.UtcNow < MovieStartAt;

    private void GenerateSeats(Screen screen, IReadOnlyCollection<PricingPolicy> pricingPolicies)
    {
        bool isWeekend = MovieStartAt.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

        var policyLookup = pricingPolicies.ToDictionary(
            x => (x.CinemaId, x.ScreenType, x.SeatType));

        foreach (var seat in screen.Seats)
        {
            if (!policyLookup.TryGetValue((screen.CinemaId, screen.Type, seat.Type), out var policy))
                throw new DomainException(
                    $"Pricing policy not found for ScreenType '{screen.Type}' and SeatType '{seat.Type}'.");

            _seats.Add(
                ShowTimeSeat.Create(
                    showTimeId: Id,
                    seatId: seat.Id,
                    seatCode: seat.SeatCode,
                    row: seat.Row,
                    column: seat.Column,
                    colSpan: seat.ColSpan,
                    seatType: seat.Type,
                    price: policy.CalculatePrice(isWeekend),
                    status: seat.IsActive
                        ? ShowTimeSeatStatus.Available
                        : ShowTimeSeatStatus.Disabled));
        }
    }

    public void LockSeat(Guid seatId, Guid userId, DateTimeOffset lockUntil)
    {
        var seat = GetSeat(seatId);

        seat.Lock(userId, lockUntil);

        RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Locked, userId);
    }

    public void LockSeats(IEnumerable<Guid> seatIds, Guid userId, DateTimeOffset lockUntil)
    {
        var ids = seatIds.Distinct().ToList();
        if (ids.Count == 0)
            throw new DomainException("At least one seat is required.");

        if (userId == Guid.Empty)
            throw new DomainException("User ID is required.");

        var seats = ids.Select(GetSeat).ToList();

        foreach (var seat in seats)
        {
            if (seat.Status != ShowTimeSeatStatus.Available)
                throw new DomainException($"Seat '{seat.SeatCode}' is not available.");
        }

        foreach (var seat in seats)
        {
            seat.Lock(userId, lockUntil);
            RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Locked, userId);
        }
    }

    public void ExtendSeatLock(
        Guid seatId,
        Guid userId,
        Guid bookingId,
        DateTimeOffset now,
        DateTimeOffset lockUntil)
    {
        var seat = GetSeat(seatId);

        seat.ExtendLock(userId, bookingId, now, lockUntil);
        RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Locked, userId);
    }

    public bool AreSeatsReservedByBooking(
        IEnumerable<Guid> seatIds,
        Guid userId,
        Guid bookingId,
        DateTimeOffset now)
    {
        var ids = seatIds.ToList();
        return ids.Count > 0 && ids.All(id =>
        {
            var seat = _seats.FirstOrDefault(x => x.Id == id);
            return seat is not null
                && seat.Status == ShowTimeSeatStatus.Locked
                && seat.LockedBy == userId
                && seat.BookingId == bookingId
                && seat.LockedUntil > now;
        });
    }

    public void ReleaseSeat(Guid seatId, Guid userId)
    {
        var seat = GetSeat(seatId);

        seat.Release(userId);

        RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Available);
    }

    public void ReleaseSeats(IEnumerable<Guid> seatIds, Guid userId)
    {
        var ids = seatIds.Distinct().ToList();
        if (ids.Count == 0)
            throw new DomainException("At least one seat is required.");

        var seats = ids.Select(GetSeat).ToList();

        foreach (var seat in seats)
        {
            if (seat.Status != ShowTimeSeatStatus.Locked)
                throw new DomainException($"Seat '{seat.SeatCode}' is not locked.");

            if (seat.LockedBy != userId)
                throw new DomainException($"Seat '{seat.SeatCode}' is not locked by the user.");
        }

        foreach (var seat in seats)
        {
            seat.Release(userId);
            RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Available);
        }
    }

    public void ReleaseSeatsIfLocked(IEnumerable<Guid> seatIds, Guid userId)
    {
        foreach (var seatId in seatIds)
        {
            var seat = _seats.FirstOrDefault(x => x.Id == seatId);
            if (seat is not null && seat.TryReleaseIfLockedBy(userId))
            {
                RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Available);
            }
        }
    }

    public void ReleaseSeatsForBookingIfLocked(
        IEnumerable<Guid> seatIds,
        Guid userId,
        Guid bookingId)
    {
        foreach (var seatId in seatIds)
        {
            var seat = _seats.FirstOrDefault(x => x.Id == seatId);
            if (seat is not null && seat.TryReleaseIfReservedBy(userId, bookingId))
            {
                RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Available);
            }
        }
    }

    public void ReleaseExpiredSeats(DateTimeOffset now)
    {
        foreach (var seat in _seats)
        {
            if (seat.ReleaseExpired(now))
                RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Available);
        }
    }

    public void MarkSeatsAsSold(Guid bookingId, Guid userId, IEnumerable<Guid> seatIds)
    {
        var now = DateTimeOffset.UtcNow;
        var ids = seatIds.Distinct().ToList();
        if (ids.Count == 0)
            throw new DomainException("At least one seat is required.");

        var seats = ids.Select(GetSeat).ToList();

        foreach (var seat in seats)
        {
            if (seat.Status != ShowTimeSeatStatus.Locked)
                throw new DomainException($"Seat '{seat.SeatCode}' is not locked.");

            if (seat.LockedBy != userId)
                throw new DomainException($"Seat '{seat.SeatCode}' is not locked by this user.");

            if (seat.BookingId != bookingId)
                throw new DomainException($"Seat '{seat.SeatCode}' is not reserved for this booking.");

            if (seat.LockedUntil is null || seat.LockedUntil <= now)
                throw new DomainException($"Seat '{seat.SeatCode}' lock has expired.");
        }

        foreach (var seat in seats)
        {
            seat.Sell(bookingId, userId, now);

            RaiseSeatStatusChangedEvent(seat, ShowTimeSeatStatus.Sold);
        }
    }

    public void ValidateOrphanSeats(IEnumerable<Guid> selectedSeatIds)
    {
        OrphanSeatValidator.Validate(_seats, selectedSeatIds);
    }

    public void ValidateContiguousSeats(IEnumerable<Guid> selectedSeatIds)
    {
        ContiguousSeatValidator.Validate(_seats, selectedSeatIds);
    }

    private ShowTimeSeat GetSeat(Guid seatId)
    {
        return _seats.FirstOrDefault(x => x.Id == seatId)
            ?? throw new DomainException($"Seat '{seatId}' was not found.");
    }

    private void RaiseSeatStatusChangedEvent(ShowTimeSeat seat, ShowTimeSeatStatus status, Guid? lockedBy = null)
    {
        AddDomainEvent(
            new ShowTimeSeatStatusChangedEvent(
                Id,
                seat.Id,
                seat.SeatCode,
                status,
                lockedBy,
                seat.BookingId));
    }
}