using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;

namespace CinemaTicketBooking.Application.Features.PricingPolicies.Services;

public interface IPricingPolicyQueryService
{
    Task<PagedResult<PricingPolicyDto>> GetPagedPricingPoliciesAsync(
        int pageNumber,
        int pageSize,
        Guid? cinemaId,
        ScreenType? screenType,
        SeatType? seatType,
        CancellationToken ct = default);
}