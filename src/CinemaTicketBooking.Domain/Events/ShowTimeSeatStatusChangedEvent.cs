namespace CinemaTicketBooking.Domain.Events;

public sealed record ShowTimeSeatStatusChangedEvent(
    Guid ShowTimeId,
    Guid SeatId,
    string SeatCode,
    ShowTimeSeatStatus Status,
    Guid? LockedBy,
    Guid? BookingId) : DomainEvent;
