using CinemaTicketBooking.Application.Abstractions.Notifications;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace CinemaTicketBooking.Infrastructure.Notifications;

public sealed class EmailNotificationSender : INotificationSender
{
    private readonly EmailOptions _options;

    public EmailNotificationSender(IOptions<EmailOptions> options) =>
        _options = options.Value;

    public async Task<ChannelResult> SendAsync(NotificationContext context, CancellationToken ct)
    {
        try
        {
            using var smtpClient = CreateSmtpClient();
            using var mailMessage = CreateMailMessage(context);

            await smtpClient.SendMailAsync(mailMessage);

            return ChannelResult.Success();
        }
        catch (Exception ex)
        {
            return ChannelResult.Failure(ex.Message);
        }
    }

    private SmtpClient CreateSmtpClient()
    {
        var smtpClient = new SmtpClient(_options.SmtpServer, _options.SmtpPort)
        {
            EnableSsl = _options.EnableSsl,
            Timeout = _options.TimeoutMs
        };

        if (!string.IsNullOrWhiteSpace(_options.Username) &&
            !string.IsNullOrWhiteSpace(_options.Password))
        {
            smtpClient.Credentials = new NetworkCredential(
                _options.Username,
                _options.Password);
        }

        return smtpClient;
    }

    private MailMessage CreateMailMessage(NotificationContext context)
    {
        var mailMessage = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName),
            Subject = context.Subject,
            Body = context.Body,
            IsBodyHtml = context.IsHtml,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };

        mailMessage.To.Add(new MailAddress(context.Recipient));
        
        return mailMessage;
    }
}
