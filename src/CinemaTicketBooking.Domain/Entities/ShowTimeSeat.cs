namespace CinemaTicketBooking.Domain.Entities;

public class ShowTimeSeat : BaseEntity
{
    public Guid ShowTimeId { get; private set; }

    public Guid SeatId { get; private set; }

    public string SeatCode { get; private set; } = string.Empty;

    public int Row { get; private set; }

    public int Column { get; private set; }

    public int ColSpan { get; private set; }

    public SeatType SeatType { get; private set; }

    public ShowTimeSeatStatus Status { get; private set; }

    public decimal Price { get; private set; }

    public Guid? BookingId { get; private set; }

    public Guid? LockedBy { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public byte[]? RowVersion { get; private set; }

    public static ShowTimeSeat Create(
        Guid showTimeId,
        Guid seatId,
        string seatCode,
        int row,
        int column,
        int colSpan,
        SeatType seatType,
        ShowTimeSeatStatus status,
        decimal price)
    {
        var showTimeSeat = new ShowTimeSeat
        {
            ShowTimeId = showTimeId,
            SeatId = seatId,
            SeatCode = seatCode,
            Row = row,
            Column = column,
            ColSpan = colSpan,
            SeatType = seatType,
            Status = status,
            Price = price,
        };

        return showTimeSeat;
    }

    public void Lock(Guid userId, DateTimeOffset lockUntil)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User ID is required.");

        if (lockUntil <= DateTimeOffset.UtcNow)
            throw new DomainException("Lock expiration must be in the future.");

        if (Status != ShowTimeSeatStatus.Available)
            throw new DomainException($"Seat '{SeatCode}' is not available.");

        Status = ShowTimeSeatStatus.Locked;
        LockedBy = userId;
        LockedUntil = lockUntil;
    }

    public void ExtendLock(
        Guid userId,
        Guid bookingId,
        DateTimeOffset now,
        DateTimeOffset lockUntil)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User ID is required.");

        if (bookingId == Guid.Empty)
            throw new DomainException("Booking ID is required.");

        if (Status != ShowTimeSeatStatus.Locked)
            throw new DomainException($"Seat '{SeatCode}' is no longer available.");

        if (LockedBy != userId)
            throw new DomainException($"Seat '{SeatCode}' is locked by another user.");

        if (BookingId is not null && BookingId != bookingId)
            throw new DomainException($"Seat '{SeatCode}' is reserved by another booking.");

        if (LockedUntil is null || LockedUntil <= now)
            throw new DomainException($"Seat '{SeatCode}' lock has expired.");

        if (lockUntil <= now)
            throw new DomainException("Lock expiration must be in the future.");

        if (LockedUntil is not null && lockUntil <= LockedUntil)
            throw new DomainException($"Seat '{SeatCode}' lock can only be extended to a later time.");

        LockedUntil = lockUntil;
        BookingId = bookingId;
    }

    public void Release(Guid userId)
    {
        if (Status != ShowTimeSeatStatus.Locked)
            throw new DomainException($"Seat '{SeatCode}' is not locked.");

        if (LockedBy != userId)
            throw new DomainException($"Seat '{SeatCode}' is not locked by the user.");

        if (BookingId is not null)
            throw new DomainException($"Seat '{SeatCode}' is reserved for a booking.");

        ClearLock();
    }

    public bool TryReleaseIfLockedBy(Guid userId)
    {
        if (Status != ShowTimeSeatStatus.Locked || LockedBy != userId || BookingId is not null)
            return false;

        ClearLock();
        return true;
    }

    public bool TryReleaseIfReservedBy(Guid userId, Guid bookingId)
    {
        if (Status != ShowTimeSeatStatus.Locked ||
            LockedBy != userId ||
            BookingId != bookingId)
        {
            return false;
        }

        ClearLock();
        return true;
    }

    public bool ReleaseExpired(DateTimeOffset now)
    {
        if (Status != ShowTimeSeatStatus.Locked)
            return false;

        if (LockedUntil is null || LockedUntil > now)
            return false;

        ClearLock();
        return true;
    }

    public void Sell(Guid bookingId, Guid userId, DateTimeOffset now)
    {
        if (bookingId == Guid.Empty)
            throw new DomainException("Booking ID is required.");

        if (userId == Guid.Empty)
            throw new DomainException("User ID is required.");

        if (Status != ShowTimeSeatStatus.Locked)
            throw new DomainException($"Seat '{SeatCode}' is not locked.");

        if (LockedBy != userId)
            throw new DomainException($"Seat '{SeatCode}' is not locked by this user.");

        if (BookingId != bookingId)
            throw new DomainException($"Seat '{SeatCode}' is not reserved for this booking.");

        if (LockedUntil is null || LockedUntil <= now)
            throw new DomainException($"Seat '{SeatCode}' lock has expired.");

        Status = ShowTimeSeatStatus.Sold;
        BookingId = bookingId;

        LockedBy = null;
        LockedUntil = null;
    }

    private void ClearLock()
    {
        Status = ShowTimeSeatStatus.Available;
        BookingId = null;
        LockedBy = null;
        LockedUntil = null;
    }
}