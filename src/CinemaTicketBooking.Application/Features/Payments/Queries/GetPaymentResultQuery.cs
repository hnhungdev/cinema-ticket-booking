using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;

namespace CinemaTicketBooking.Application.Features.Payments.Queries;

public sealed record GetPaymentResultQuery(string GatewayTransactionId, Guid CustomerId)
    : IQuery<PaymentResultDto>;

public sealed class GetPaymentResultQueryValidator : AbstractValidator<GetPaymentResultQuery>
{
    public GetPaymentResultQueryValidator()
    {
        RuleFor(x => x.GatewayTransactionId)
            .NotEmpty()
            .WithMessage("Gateway transaction ID is required.");

        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("Customer ID is required.");
    }
}

public sealed class GetPaymentResultQueryHandler(IPaymentQueryService paymentQueryService)
    : IQueryHandler<GetPaymentResultQuery, PaymentResultDto>
{
    public async Task<PaymentResultDto> Handle(GetPaymentResultQuery query, CancellationToken ct)
    {
        var result = await paymentQueryService.GetPaymentResultAsync(
                query.GatewayTransactionId,
                query.CustomerId,
                ct)
            ?? throw new NotFoundException("Payment result not found.");

        return result;
    }
}