namespace CinemaTicketBooking.Application.Features.Cinemas.Dtos;

public sealed record UpdateCinemaDto(
    string Name,
    string Address,
    string ImageUrl);