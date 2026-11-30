using CinemaTicketBooking.Application.Features.Payments.Dtos;

namespace CinemaTicketBooking.Application.Features.Payments.Services;

public interface IPaymentServiceFactory
{
    IPaymentService GetService(PaymentMethod method);

    IReadOnlyList<PaymentGatewayOptionDto> GetAvailableOptions();
}
