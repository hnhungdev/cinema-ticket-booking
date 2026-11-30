namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public record BookingSummaryDto
{
    public Guid BookingId { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string CinemaName { get; set; } = string.Empty;
    public string ScreenCode { get; set; } = string.Empty;
    public string MovieName { get; set; } = string.Empty;
    public DateOnly ShowTimeDate { get; set; }
    public DateTimeOffset ShowTimeStartAt { get; set; }
    public BookingStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}