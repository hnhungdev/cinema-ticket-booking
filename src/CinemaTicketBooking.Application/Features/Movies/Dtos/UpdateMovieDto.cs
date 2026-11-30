namespace CinemaTicketBooking.Application.Features.Movies.Dtos;

public sealed record UpdateMovieDto(
    string Name,
    string Description,
    string ImageUrl,
    string Studio,
    string Director,
    string? OfficialTrailerUrl,
    int Duration,
    MovieGenre Genre);