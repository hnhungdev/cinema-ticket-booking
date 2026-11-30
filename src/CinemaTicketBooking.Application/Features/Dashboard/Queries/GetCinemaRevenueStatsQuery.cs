using CinemaTicketBooking.Application.Features.Dashboard.Dtos;
using CinemaTicketBooking.Application.Features.Dashboard.Services;

namespace CinemaTicketBooking.Application.Features.Dashboard.Queries;

public record GetCinemaRevenueStatsQuery : IQuery<IReadOnlyList<CinemaRevenueDto>>;

public class GetCinemaRevenueStatsHandler(IDashboardService dashboardService) : IQueryHandler<GetCinemaRevenueStatsQuery, IReadOnlyList<CinemaRevenueDto>>
{
    public async Task<IReadOnlyList<CinemaRevenueDto>> Handle(GetCinemaRevenueStatsQuery query, CancellationToken ct)
    {
        return await dashboardService.GetCinemaRevenueStats(ct);
    }
}
