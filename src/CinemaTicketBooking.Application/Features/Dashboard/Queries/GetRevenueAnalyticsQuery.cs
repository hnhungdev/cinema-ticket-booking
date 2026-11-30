using CinemaTicketBooking.Application.Features.Dashboard.Dtos;
using CinemaTicketBooking.Application.Features.Dashboard.Services;

namespace CinemaTicketBooking.Application.Features.Dashboard.Queries;

public record GetRevenueAnalyticsQuery(string Period = "monthly") : IQuery<RevenueChartDto>;

public class GetRevenueAnalyticsHandler(IDashboardService dashboardService) 
    : IQueryHandler<GetRevenueAnalyticsQuery, RevenueChartDto>
{
    public async Task<RevenueChartDto> Handle(GetRevenueAnalyticsQuery query, CancellationToken ct)
    {
        return await dashboardService.GetRevenueAnalyticsAsync(query.Period, ct);
    }
}
