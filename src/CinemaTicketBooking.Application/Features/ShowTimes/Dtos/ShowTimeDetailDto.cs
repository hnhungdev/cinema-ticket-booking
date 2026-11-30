namespace CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

public sealed record ShowTimeDetailDto(
    Guid Id,
    Guid MovieId,
    string MovieName,
    string MovieImageUrl,
    string MovieGenre,
    int MovieDuration,
    Guid ScreenId,
    string ScreenCode,
    int RowCount,
    int ColumnCount,
    Guid CinemaId,
    string CinemaName,
    string CinemaAddress,
    string SeatMap,
    DateTimeOffset StartAt,
    ScreenType Format,
    int SeatCount,
    int AvailableSeatCount,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ShowTimeSeatDto> Seats
);

public sealed record ShowTimeSeatDto(
    Guid Id,
    string Code,
    int Row,
    int Column,
    int ColSpan,
    SeatType Type,
    ShowTimeSeatStatus Status,
    decimal Price,
    Guid? LockedBy,
    Guid? BookingId
);
