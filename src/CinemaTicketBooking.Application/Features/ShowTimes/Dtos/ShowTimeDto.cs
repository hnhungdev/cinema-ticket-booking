namespace CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

public sealed record ShowTimeDto(
    Guid Id,
    Guid MovieId,
    string MovieName,
    string MovieImageUrl,
    string MovieGenre,
    int MovieDuration,
    Guid ScreenId,
    string ScreenCode,
    Guid CinemaId,
    string CinemaName,
    string CinemaAddress,
    DateOnly ShowDate,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    ScreenType Format,
    int SeatCount,
    int AvailableSeatCount,
    DateTimeOffset CreatedAt
);
