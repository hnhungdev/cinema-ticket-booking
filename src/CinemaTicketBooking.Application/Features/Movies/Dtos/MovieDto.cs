namespace CinemaTicketBooking.Application.Features.Movies.Dtos;

public sealed record MovieDto(
    Guid Id,
    string Name,
    string Description,
    string ImageUrl,
    string Studio,
    string Director,
    string? OfficialTrailerUrl,
    int Duration,
    MovieGenre Genre,
    MovieStatus Status,
    DateOnly ReleaseDate,
    DateOnly? EndDate
);
