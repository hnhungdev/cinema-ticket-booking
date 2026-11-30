namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public record CreateBookingResponse(
    Guid BookingId,
    DateTimeOffset PaymentExpiresAt,
    decimal TotalPrice,
    PaymentAttemptStatus PaymentStatus,
    string? PaymentUrl = null,
    PaymentRedirectBehavior? RedirectBehavior = null,
    Guid? PaymentTransactionId = null,
    string? GatewayTransactionId = null);
