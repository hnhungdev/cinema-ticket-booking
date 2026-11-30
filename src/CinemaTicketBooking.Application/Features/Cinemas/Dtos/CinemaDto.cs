namespace CinemaTicketBooking.Application.Features.Cinemas.Dtos;

public sealed record CinemaDto(
    Guid Id,
    string Name,
    string ImageUrl,
    string Address,
    bool IsActive,
    DateTimeOffset CreatedAt
);
