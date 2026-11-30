namespace CinemaTicketBooking.Application.Features.Screens.Dtos;

public sealed record CreateScreenDto(
    Guid CinemaId,
    string Code,
    string SeatMap,
    ScreenType ScreenType);