namespace CinemaTicketBooking.Application.Abstractions.Notifications;

public sealed class NotificationContext
{
    public string Recipient { get; init; } = string.Empty;

    public string Subject { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public bool IsHtml { get; init; } = true;
}