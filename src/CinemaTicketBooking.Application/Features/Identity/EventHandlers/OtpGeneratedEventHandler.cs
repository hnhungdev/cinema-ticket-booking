using CinemaTicketBooking.Application.Abstractions.Notifications;
using CinemaTicketBooking.Application.Features.Identity.EventHandlers;

public sealed class OtpGeneratedEventHandler(
    INotificationSender notificationSender)
    : INotificationHandler<OtpGeneratedEvent>
{
    public async Task Handle(
        OtpGeneratedEvent notification,
        CancellationToken ct)
    {
        var context = new NotificationContext
        {
            Recipient = notification.Email,
            Subject = "Mã xác thực OTP",
            Body = $"""
                    Xin chào,

                    Mã OTP của bạn là: <b>{notification.Otp}</b>

                    Mã có hiệu lực trong 5 phút.

                    Nếu bạn không yêu cầu mã này, vui lòng bỏ qua email.
                    """,
            IsHtml = true
        };

        await notificationSender.SendAsync(context, ct);
    }
}