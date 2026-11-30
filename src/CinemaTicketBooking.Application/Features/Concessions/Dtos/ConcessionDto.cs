namespace CinemaTicketBooking.Application.Features.Concessions.Dtos;

public sealed record ConcessionDto(
    Guid Id,
    string Name,
    decimal Price,
    string ImageUrl,
    bool IsActive,
    DateTimeOffset CreatedAt
);
