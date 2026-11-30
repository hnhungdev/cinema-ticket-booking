namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public sealed record CreateBookingDto(
    Guid ShowTimeId,
    List<Guid> SelectedSeatIds,
    List<SelectedConcessionDto> Concessions,
    string PaymentMethod);

public record SelectedConcessionDto(
    Guid ConcessionId,
    int Quantity);