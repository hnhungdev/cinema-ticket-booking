using CinemaTicketBooking.Application.Features.Dashboard.Dtos;
using CinemaTicketBooking.Application.Features.Dashboard.Services;


namespace CinemaTicketBooking.Application.Features.Dashboard.Queries;

public sealed record GetTopPerformingMoviesQuery : IQuery<IReadOnlyList<MoviePerformanceDto>>;

public class GetTopPerformingMoviesHandler(IDashboardService dashboardService) : IQueryHandler<GetTopPerformingMoviesQuery, IReadOnlyList<MoviePerformanceDto>>
{
    public async Task<IReadOnlyList<MoviePerformanceDto>> Handle(GetTopPerformingMoviesQuery query, CancellationToken ct)
    {
        return await dashboardService.GetTopPerformingMoviesAsync(ct);
    }
}
