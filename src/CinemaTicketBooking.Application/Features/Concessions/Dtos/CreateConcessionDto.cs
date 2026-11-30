namespace CinemaTicketBooking.Application.Features.Concessions.Dtos;

public sealed record CreateConcessionDto(
    string Name,
    decimal Price,
    string ImageUrl);