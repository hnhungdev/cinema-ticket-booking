using CinemaTicketBooking.Application.Features.Dashboard.Dtos;
using CinemaTicketBooking.Application.Features.Dashboard.Services;

namespace CinemaTicketBooking.Application.Features.Dashboard.Queries;

public record GetDashboardSummaryQuery : IQuery<DashboardSummaryDto>;

public class GetDashboardSummaryHandler(IDashboardService dashboardService) : IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery query, CancellationToken ct)
    {
        return await dashboardService.GetDashboardSummaryAsync(ct);
    }
}
