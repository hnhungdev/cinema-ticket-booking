namespace CinemaTicketBooking.Application.Features.Dashboard.Dtos;

public record DashboardSummaryDto(
    decimal TodayRevenue,
    int TodayTickets,
    decimal TodayConcessionRevenue,
    int TotalNowShowingMovies,
    decimal RevenueTrend,
    decimal TicketTrend,
    decimal ConcessionTrend
);

public record RevenueChartDto(
    List<string> Labels,
    List<decimal> Data
);

public record CinemaRevenueDto(
    string CinemaName,
    decimal Revenue,
    decimal Percentage
);

public record MoviePerformanceDto(
    Guid MovieId,
    string Title,
    string ThumbnailUrl,
    string Genre,
    DateTimeOffset ReleaseDate,
    decimal Revenue,
    int TicketsSold
);
