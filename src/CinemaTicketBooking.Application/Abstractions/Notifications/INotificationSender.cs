namespace CinemaTicketBooking.Application.Abstractions.Notifications;

public interface INotificationSender
{
    Task<ChannelResult> SendAsync(NotificationContext context, CancellationToken ct);
}
