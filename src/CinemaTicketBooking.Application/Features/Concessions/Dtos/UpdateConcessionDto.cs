namespace CinemaTicketBooking.Application.Features.Concessions.Dtos;

public sealed record UpdateConcessionDto(
    string Name,
    decimal Price,
    string ImageUrl);