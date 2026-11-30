namespace CinemaTicketBooking.Infrastructure.Persistence.Options;

public sealed class RedisOptions
{
    public string EndPoint { get; set; } = string.Empty;

    public string? Password { get; set; }
}