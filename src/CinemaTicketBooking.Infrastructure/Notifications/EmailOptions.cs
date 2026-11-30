namespace CinemaTicketBooking.Infrastructure.Notifications;

public sealed class EmailOptions
{
    public const string SectionName = "EmailSettings";

    public string SmtpServer { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string FromAddress { get; set; } = "admin@cinema.com";
    public string FromName { get; set; } = "Admin";
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool EnableSsl { get; set; }
    public int TimeoutMs { get; set; } = 30000;
}
