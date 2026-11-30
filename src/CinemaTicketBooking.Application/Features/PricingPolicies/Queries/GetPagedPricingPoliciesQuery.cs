using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;
using CinemaTicketBooking.Application.Features.PricingPolicies.Services;

namespace CinemaTicketBooking.Application.Features.PricingPolicies.Queries;

public sealed record GetPagedPricingPoliciesQuery(
    int PageNumber,
    int PageSize,
    Guid? CinemaId = null,
    ScreenType? ScreenType = null,
    SeatType? SeatType = null)
    : IQuery<PagedResult<PricingPolicyDto>>;

public class GetPagedPricingPoliciesValidator : AbstractValidator<GetPagedPricingPoliciesQuery>
{
    public GetPagedPricingPoliciesValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.CinemaId)
            .Must(cinemaId => !cinemaId.HasValue || cinemaId.Value != Guid.Empty)
            .WithMessage("Cinema ID is invalid.");

        RuleFor(x => x.ScreenType)
            .Must(screenType => screenType is null || Enum.IsDefined(screenType.Value))
            .WithMessage("Invalid screen type.");

        RuleFor(x => x.SeatType)
            .Must(seatType => seatType is null || Enum.IsDefined(seatType.Value))
            .WithMessage("Invalid seat type.");
    }
}

public class GetPagedPricingPoliciesHandler(IPricingPolicyQueryService service) 
    : IQueryHandler<GetPagedPricingPoliciesQuery, PagedResult<PricingPolicyDto>>
{
    public async Task<PagedResult<PricingPolicyDto>> Handle(GetPagedPricingPoliciesQuery query, CancellationToken ct)
    {
        return await service.GetPagedPricingPoliciesAsync(
            query.PageNumber,
            query.PageSize,
            query.CinemaId,
            query.ScreenType,
            query.SeatType,
            ct
        );
    }
}

