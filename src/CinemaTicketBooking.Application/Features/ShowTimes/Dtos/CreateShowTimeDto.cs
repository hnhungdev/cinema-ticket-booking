namespace CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

public sealed record CreateShowTimeDto(
    Guid MovieId,
    Guid ScreenId,
    DateTimeOffset StartAt);