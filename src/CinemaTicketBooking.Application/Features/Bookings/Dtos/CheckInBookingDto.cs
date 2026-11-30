namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public sealed record CheckInBookingDto
{
    public required string Code { get; init; }
}
