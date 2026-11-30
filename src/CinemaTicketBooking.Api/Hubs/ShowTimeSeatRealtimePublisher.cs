using CinemaTicketBooking.Application.Abstractions;
using CinemaTicketBooking.Domain.Events;
using Microsoft.AspNetCore.SignalR;

namespace CinemaTicketBooking.Api.Hubs;

public class ShowTimeSeatRealtimePublisher(IHubContext<ShowTimeSeatStatusHub> hubContext) : IShowTimeSeatRealtimePublisher
{
    public async Task PublishShowTimeSeatStatusChangedAsync(ShowTimeSeatStatusChangedEvent @event, CancellationToken ct)
    {
        var groupName = ShowTimeSeatStatusHub.BuildShowTimeGroup(@event.ShowTimeId);
        await hubContext.Clients.Group(groupName).SendAsync(ShowTimeSeatStatusHub.ShowTimeSeatStatusChangedEvent, @event, ct);
    }
}
