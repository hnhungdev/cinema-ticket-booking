namespace CinemaTicketBooking.Application.Features.Cinemas.Dtos;

public sealed record CreateCinemaDto(
    string Name,
    string Address,
    string ImageUrl);