using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;

namespace CinemaTicketBooking.Application.Features.Payments.Queries;

public class GetAvailableGatewaysQuery : IQuery<IReadOnlyList<PaymentGatewayOptionDto>>;

public class GetAvailableGatewaysHandler(IPaymentServiceFactory gatewayFactory) 
    : IQueryHandler<GetAvailableGatewaysQuery, IReadOnlyList<PaymentGatewayOptionDto>>
{
    public Task<IReadOnlyList<PaymentGatewayOptionDto>> Handle(GetAvailableGatewaysQuery query, CancellationToken ct)
    {
        var options = gatewayFactory.GetAvailableOptions();
        return Task.FromResult(options);
    }
}