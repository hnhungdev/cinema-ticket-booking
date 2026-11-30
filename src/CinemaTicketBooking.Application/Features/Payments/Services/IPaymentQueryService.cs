using CinemaTicketBooking.Application.Features.Payments.Dtos;

namespace CinemaTicketBooking.Application.Features.Payments.Services;

public interface IPaymentQueryService
{
    Task<PaymentResultDto?> GetPaymentResultAsync(
        string gatewayTransactionId,
        Guid customerId,
        CancellationToken ct = default);
}