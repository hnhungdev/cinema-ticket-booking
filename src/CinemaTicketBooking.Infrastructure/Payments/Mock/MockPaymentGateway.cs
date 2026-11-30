using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;

namespace CinemaTicketBooking.Infrastructure.Payments.Mock;

public sealed class MockPaymentGateway : IPaymentService
{
    public PaymentMethod Method => PaymentMethod.Mock;

    public PaymentRedirectBehavior RedirectBehavior => PaymentRedirectBehavior.Redirect;

    public string Icon => string.Empty;

    public bool IsAvailable => true;

    public Task<CreatePaymentResult> CreatePaymentAsync(
        CreatePaymentRequest request,
        CancellationToken ct = default)
    {
        var gatewayTransactionId = $"MOCK-{request.PaymentAttemptId:N}";
        var paymentUrl =
            $"/mock-payment?txnRef={Uri.EscapeDataString(gatewayTransactionId)}";

        return Task.FromResult(new CreatePaymentResult(
            Success: true,
            PaymentUrl: paymentUrl,
            GatewayTransactionId: gatewayTransactionId,
            RedirectBehavior: RedirectBehavior));
    }

    public Task<ConfirmPaymentResult> ConfirmPaymentAsync(
        ConfirmPaymentRequest request,
        CancellationToken ct = default)
    {
        if (!request.GatewayResponseParams.TryGetValue("mock_success", out var successValue)
            || !bool.TryParse(successValue, out var succeeded))
        {
            return Task.FromResult(new ConfirmPaymentResult(
                IsVerified: false,
                IsSuccess: false,
                BookingId: request.BookingId,
                GatewayTransactionId: request.GatewayTransactionId,
                ErrorMessage: "Invalid mock payment result."));
        }

        return Task.FromResult(new ConfirmPaymentResult(
            IsVerified: true,
            IsSuccess: succeeded,
            BookingId: request.BookingId,
            GatewayTransactionId: request.GatewayTransactionId,
            ErrorMessage: succeeded ? null : "Mock payment was declined.",
            Amount: succeeded ? request.ExpectedAmount : null));
    }
}
