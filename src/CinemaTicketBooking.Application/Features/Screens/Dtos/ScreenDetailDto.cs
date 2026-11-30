namespace CinemaTicketBooking.Application.Features.Screens.Dtos;

public sealed record ScreenDetailDto(
    Guid Id,
    Guid CinemaId,
    string Code,
    int RowCount,
    int ColumnCount,
    int TotalSeats,
    string SeatMap,
    ScreenType Type,
    bool IsActive,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ScreenSeatDto> Seats
);

public sealed record ScreenSeatDto(
    Guid Id,
    string Code,
    int Row,
    int Column,
    int ColSpan,
    SeatType Type,
    bool IsActive
);

