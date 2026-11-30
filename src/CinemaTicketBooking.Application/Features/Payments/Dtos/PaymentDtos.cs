namespace CinemaTicketBooking.Application.Features.Payments.Dtos;

public sealed record CreatePaymentRequest(
    Guid BookingId,
    Guid PaymentAttemptId,
    decimal Amount,
    string OrderDescription);

public sealed record CreatePaymentResult(
    bool Success,
    string PaymentUrl,
    string GatewayTransactionId,
    PaymentRedirectBehavior RedirectBehavior,
    string? ErrorMessage = null);

public sealed record ConfirmPaymentRequest(
    Guid BookingId,
    string GatewayTransactionId,
    Dictionary<string, string> GatewayResponseParams,
    decimal ExpectedAmount = 0);

public sealed record ConfirmPaymentResult(
    bool IsVerified,
    bool IsSuccess,
    Guid BookingId,
    string GatewayTransactionId,
    string? ErrorMessage = null,
    decimal? Amount = null);

public sealed record PaymentGatewayOptionDto(
    string Method,
    string DisplayName,
    PaymentRedirectBehavior RedirectBehavior,
    string Icon);
