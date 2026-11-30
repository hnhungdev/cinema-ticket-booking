namespace CinemaTicketBooking.Infrastructure.Otp;

public class OtpOptions
{
    public int Length { get; set; }
    public int ExpirationMinutes { get; set; }
    public int MaxAttempts { get; set; }
}
