namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public sealed record AdminBookingDto(
    Guid BookingId,
    string BookingCode,
    string CheckInCode,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhoneNumber,
    string MovieName,
    string MovieThumbnailUrl,
    Guid CinemaId,
    string CinemaName,
    string ScreenCode,
    ScreenType ScreenType,
    DateOnly ShowTimeDate,
    DateTimeOffset ShowTimeStartAt,
    BookingStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BookingTicketDto> Seats,
    IReadOnlyList<BookingConcessionDto> Concessions);
