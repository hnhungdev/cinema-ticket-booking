using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;
using CinemaTicketBooking.Application.Features.PricingPolicies.Services;
using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class PricingPolicyQueryService : IPricingPolicyQueryService
{
    private readonly AppDbContext _dbContext;

    public PricingPolicyQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<PricingPolicyDto>> GetPagedPricingPoliciesAsync(
        int pageNumber,
        int pageSize,
        Guid? cinemaId,
        ScreenType? screenType,
        SeatType? seatType,
        CancellationToken ct = default)
    {
        var query = _dbContext.PricingPolicies
            .AsNoTracking();

        if (cinemaId.HasValue)
            query = query.Where(x => x.CinemaId == cinemaId.Value);

        if (screenType.HasValue)
            query = query.Where(x => x.ScreenType == screenType.Value);

        if (seatType.HasValue)
            query = query.Where(x => x.SeatType == seatType.Value);

        return await query
            .OrderBy(x => x.CinemaId)
            .ThenBy(x => x.ScreenType)
            .ThenBy(x => x.SeatType)
            .ToPagedResultAsync(
                x => new PricingPolicyDto(
                    x.Id,
                    x.CinemaId,
                    x.BasePrice,
                    x.ScreenType,
                    x.SeatType,
                    x.ScreenCoefficient,
                    x.SeatCoefficient,
                    x.WeekendCoefficient,
                    x.BasePrice  * x.ScreenCoefficient * x.SeatCoefficient,
                    x.BasePrice  * x.ScreenCoefficient * x.SeatCoefficient * x.WeekendCoefficient,
                    x.CreatedAt
                ),
                pageNumber,
                pageSize,
                ct);
    }
}