namespace CinemaTicketBooking.Application.Common.Options;

public sealed class BookingTimingOptions
{
    public const string SectionName = "BookingTimings";

    public int SeatSelectionHoldMinutes { get; set; } = 5;
    public int PaymentSeatHoldMinutes { get; set; } = 16;
    public int PaymentExpirationMinutes { get; set; } = 15;
}
