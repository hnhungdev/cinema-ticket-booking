namespace CinemaTicketBooking.Application.Features.Payments.Dtos;

public record VerifyPaymentResponse(
    Guid BookingId,
    Guid PaymentTransactionId,
    bool IsSuccess,
    string? CheckinQrCode,
    string Status,
    bool IsVerified,
    string? ErrorMessage = null,
    IReadOnlyList<PaymentGatewayOptionDto>? AvailableGateways = null);
