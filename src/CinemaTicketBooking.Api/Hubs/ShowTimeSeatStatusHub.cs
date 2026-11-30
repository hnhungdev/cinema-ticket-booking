using Microsoft.AspNetCore.SignalR;

namespace CinemaTicketBooking.Api.Hubs;

[AllowAnonymous]
public class ShowTimeSeatStatusHub : Hub
{
    public const string ShowTimeSeatStatusChangedEvent = "showtime-seat-status-changed";

    public Task SubscribeShowTime(Guid showTimeId)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, BuildShowTimeGroup(showTimeId));
    }

    public Task UnsubscribeShowTime(Guid showTimeId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, BuildShowTimeGroup(showTimeId));
    }

    public static string BuildShowTimeGroup(Guid showTimeId) => $"showtime:{showTimeId:N}";
}
