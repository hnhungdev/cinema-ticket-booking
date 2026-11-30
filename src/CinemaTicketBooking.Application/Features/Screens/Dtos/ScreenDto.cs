namespace CinemaTicketBooking.Application.Features.Screens.Dtos;

public sealed record ScreenDto(
    Guid Id,
    Guid CinemaId,
    string Code,
    int RowCount,
    int ColumnCount,
    int TotalSeats,
    string SeatMap,
    ScreenType ScreenType,
    bool IsActive,
    int ActiveSeatCount,
    DateTimeOffset CreatedAt
);
