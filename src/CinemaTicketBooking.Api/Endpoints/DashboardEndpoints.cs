using CinemaTicketBooking.Application.Features.Dashboard.Queries;

public class DashboardEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminGroup = app.MapGroup("api/admin/dashboard")
            .WithTags("Admin - Dashboard")
            .RequireAuthorization(PermissionNames.DashboardView);
        
        adminGroup.MapGet("", GetDashboardAsync);
    }

    private static async Task<IResult> GetDashboardAsync(
        ISender sender, 
        CancellationToken ct)
    {
        var summary = await sender.Send(new GetDashboardSummaryQuery());
        var weekChart = await sender.Send(new GetRevenueAnalyticsQuery("weekly"));
        var monthChart = await sender.Send(new GetRevenueAnalyticsQuery("monthly"));
        var yearChart = await sender.Send(new GetRevenueAnalyticsQuery("yearly"));
        var cinemaRevenue = await sender.Send(new GetCinemaRevenueStatsQuery());
        var topMovies = await sender.Send(new GetTopPerformingMoviesQuery());

        var model = new 
        {
            Summary = summary,
            WeeklyRevenueChart = weekChart,
            MonthlyRevenueChart = monthChart,
            YearlyRevenueChart = yearChart,
            CinemaRevenues = cinemaRevenue,
            TopMovies = topMovies
        };
        
        return Results.Ok(model);
    }
}