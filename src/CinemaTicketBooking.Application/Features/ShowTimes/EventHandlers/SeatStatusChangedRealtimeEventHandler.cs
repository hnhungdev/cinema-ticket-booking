using CinemaTicketBooking.Domain.Events;
using Microsoft.Extensions.Logging;

namespace CinemaTicketBooking.Application.Features.ShowTimes.EventHandlers;

public class SeatStatusChangedRealtimeEventHandler : INotificationHandler<ShowTimeSeatStatusChangedEvent>
{
    private readonly IShowTimeSeatRealtimePublisher _publisher;
    private readonly ILogger<SeatStatusChangedRealtimeEventHandler> _logger;
    public SeatStatusChangedRealtimeEventHandler(
        IShowTimeSeatRealtimePublisher publisher,
        ILogger<SeatStatusChangedRealtimeEventHandler> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task Handle(ShowTimeSeatStatusChangedEvent notification, CancellationToken ct)
    {
        _logger.LogInformation("Received SeatStatusChangedRealtimeEvent");

        await _publisher.PublishShowTimeSeatStatusChangedAsync(notification, ct);

        _logger.LogInformation("Publish completed");
    }
}