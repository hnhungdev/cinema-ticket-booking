namespace  CinemaTicketBooking.Application.Features.Movies.Dtos;

public sealed record UpdateReleasePeriodDto(
    DateOnly ReleaseDate,
    DateOnly? EndDate);