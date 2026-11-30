namespace CinemaTicketBooking.Application.Features.Screens.Dtos;

public sealed record UpdateScreenDto(
    string Code,
    ScreenType ScreenType,
    string SeatMap
);