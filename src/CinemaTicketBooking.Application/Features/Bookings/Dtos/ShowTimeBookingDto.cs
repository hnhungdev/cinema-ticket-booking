namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public class ShowTimeBookingDto
{
    public Guid BookingId { get; set; }
    public required string CustomerName { get; set; }
    public string Email { get; set; } = string.Empty;
    public decimal FinalAmount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public BookingStatus Status { get; set; }
    public List<string> SeatCodes { get; set; } = [];
}
