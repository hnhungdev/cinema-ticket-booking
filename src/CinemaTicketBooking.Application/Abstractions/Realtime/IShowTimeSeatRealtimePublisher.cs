using CinemaTicketBooking.Domain.Events;

namespace CinemaTicketBooking.Application.Abstractions;

public interface IShowTimeSeatRealtimePublisher
{
    Task PublishShowTimeSeatStatusChangedAsync(ShowTimeSeatStatusChangedEvent @event, CancellationToken ct);
}

