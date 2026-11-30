using CinemaTicketBooking.Application.Features.Dashboard.Dtos;

namespace CinemaTicketBooking.Application.Features.Dashboard.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<RevenueChartDto> GetRevenueAnalyticsAsync(string period = "monthly", CancellationToken ct = default);
    Task<IReadOnlyList<CinemaRevenueDto>> GetCinemaRevenueStats(CancellationToken ct = default);
    Task<IReadOnlyList<MoviePerformanceDto>> GetTopPerformingMoviesAsync(CancellationToken ct = default);
}