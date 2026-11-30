using CinemaTicketBooking.Application.Features.Dashboard.Dtos;
using CinemaTicketBooking.Application.Features.Dashboard.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _dbContext;

    public DashboardService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default)
    {
        var todayStart = DateTimeOffset.UtcNow.Date;
        var tomorrowStart = todayStart.AddDays(1);

        var yesterdayStart = todayStart.AddDays(-1);
        var yesterdayEnd = todayStart;

        var revenues = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.BookingStatus == BookingStatus.Confirmed)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TodayRevenue = g
                    .Where(b => b.ConfirmedAt >= todayStart && b.ConfirmedAt < tomorrowStart)
                    .Sum(b => b.TotalPrice),

                TodayTickets = g
                    .Where(b => b.ConfirmedAt >= todayStart && b.ConfirmedAt < tomorrowStart)
                    .Sum(b => b.TicketCount),

                TodayConcession = g
                    .Where(b => b.ConfirmedAt >= todayStart && b.ConfirmedAt < tomorrowStart)
                    .Sum(b => b.ConcessionTotalPrice),

                YesterdayRevenue = g
                    .Where(b => b.ConfirmedAt >= yesterdayStart && b.ConfirmedAt < yesterdayEnd)
                    .Sum(b => b.TotalPrice),

                YesterdayTickets = g
                    .Where(b => b.ConfirmedAt >= yesterdayStart && b.ConfirmedAt < yesterdayEnd)
                    .Sum(b => b.TicketCount),

                YesterdayConcession = g
                    .Where(b => b.ConfirmedAt >= yesterdayStart && b.ConfirmedAt < yesterdayEnd)
                    .Sum(b => b.ConcessionTotalPrice)
            })
            .FirstOrDefaultAsync(ct);

        var totalNowShowingMovies = await _dbContext.Movies
            .AsNoTracking()
            .CountAsync(m => m.ReleaseDate <= DateOnly.FromDateTime(DateTime.UtcNow)
             && (m.EndDate.HasValue == false || m.EndDate >= DateOnly.FromDateTime(DateTime.UtcNow)));

        var todayRevenue = revenues?.TodayRevenue ?? 0m;
        var todayTickets = revenues?.TodayTickets ?? 0;
        var todayConcession = revenues?.TodayConcession ?? 0m;

        var yesterdayRevenue = revenues?.YesterdayRevenue ?? 0m;
        var yesterdayTickets = revenues?.YesterdayTickets ?? 0;
        var yesterdayConcession = revenues?.YesterdayConcession ?? 0m;

        return new DashboardSummaryDto(
            TodayRevenue: todayRevenue,
            TodayTickets: todayTickets,
            TodayConcessionRevenue: todayConcession,
            TotalNowShowingMovies: totalNowShowingMovies,
            RevenueTrend: CalculateTrend(todayRevenue, yesterdayRevenue),
            TicketTrend: CalculateTrend(todayTickets, yesterdayTickets),
            ConcessionTrend: CalculateTrend(todayConcession, yesterdayConcession));
    }

    private static decimal CalculateTrend(decimal current, decimal previous)
    {
        if (previous <= 0)
            return current > 0 ? 100m : 0m;

        return Math.Round((current - previous) / previous * 100m, 2);
    }

    private static decimal CalculateTrend(int current, int previous)
    {
        if (previous <= 0)
            return current > 0 ? 100m : 0m;

        return Math.Round((decimal)(current - previous) / previous * 100m, 2);
    }

    public async Task<IReadOnlyList<CinemaRevenueDto>> GetCinemaRevenueStats(
        CancellationToken ct = default)
    {
        var monthStart = new DateTimeOffset(
            DateTime.UtcNow.Year,
            DateTime.UtcNow.Month,
            1,
            0, 0, 0,
            TimeSpan.Zero);

        var nextMonthStart = monthStart.AddMonths(1);

        var cinemas = await _dbContext.Cinemas
            .AsNoTracking()
            .Select(c => new
            {
                c.Id,
                c.Name
            })
            .ToListAsync(ct);

        var bookingRevenues = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b =>
                b.BookingStatus == BookingStatus.Confirmed &&
                b.ConfirmedAt >= monthStart &&
                b.ConfirmedAt < nextMonthStart)
            .GroupBy(b => new
            {
                b.CinemaId,
                b.CinemaName
            })
            .Select(g => new
            {
                g.Key.CinemaId,
                Revenue = g.Sum(x => x.TotalPrice)
            })
            .ToDictionaryAsync(x => x.CinemaId, x => x.Revenue, ct);

        var totalRevenue = bookingRevenues.Values.Sum();

        return cinemas
            .Select(c =>
            {
                var revenue = bookingRevenues.GetValueOrDefault(c.Id, 0m);

                return new CinemaRevenueDto(
                    c.Name,
                    revenue,
                    totalRevenue == 0
                        ? 0
                        : Math.Round(revenue / totalRevenue * 100m, 2));
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();
    }

    public async Task<IReadOnlyList<MoviePerformanceDto>> GetTopPerformingMoviesAsync(
        CancellationToken ct = default)
    {
        var monthStart = new DateTimeOffset(
            DateTime.UtcNow.Year,
            DateTime.UtcNow.Month,
            1,
            0, 0, 0,
            TimeSpan.Zero);

        var nextMonthStart = monthStart.AddMonths(1);

        var bookingStats = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b =>
                b.BookingStatus == BookingStatus.Confirmed &&
                b.ConfirmedAt >= monthStart &&
                b.ConfirmedAt < nextMonthStart)
            .GroupBy(b => b.MovieId)
            .Select(g => new
            {
                MovieId = g.Key,
                Revenue = g.Sum(x => x.TicketTotalPrice),
                TicketsSold = g.Sum(x => x.TicketCount)
            })
            .OrderByDescending(x => x.Revenue)
            .Take(5)
            .Join(
                _dbContext.Movies.AsNoTracking(),
                stat => stat.MovieId,
                movie => movie.Id,
                (stat, movie) => new MoviePerformanceDto(
                    movie.Id,
                    movie.Name,
                    movie.ImageUrl,
                    movie.Genre.ToString(),
                    movie.CreatedAt,
                    stat.Revenue,
                    stat.TicketsSold))
            .ToListAsync(ct);

        return bookingStats;
    }

    public async Task<RevenueChartDto> GetRevenueAnalyticsAsync(
        string period = "monthly",
        CancellationToken ct = default)
    {
        period = period.ToLowerInvariant();

        return period switch
        {
            "weekly" => await GetWeeklyRevenueAsync(ct),
            "yearly" => await GetYearlyRevenueAsync(ct),
            _ => await GetMonthlyRevenueAsync(ct)
        };
    }

    private async Task<RevenueChartDto> GetWeeklyRevenueAsync(CancellationToken ct)
    {
        var today = DateTimeOffset.UtcNow.Date;

        // Monday
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var nextMonday = monday.AddDays(7);

        var revenues = await _dbContext.Bookings
            .AsNoTracking()
            .Where(x =>
                x.BookingStatus == BookingStatus.Confirmed &&
                x.ConfirmedAt >= monday &&
                x.ConfirmedAt < nextMonday)
            .GroupBy(x => x.ConfirmedAt!.Value.Date)
            .Select(g => new
            {
                Date = g.Key,
                Revenue = g.Sum(x => x.TotalPrice)
            })
            .ToDictionaryAsync(x => x.Date, x => x.Revenue, ct);

        var labels = new List<string>
        {
            "T2","T3","T4","T5","T6","T7","CN"
        };

        var data = new List<decimal>();

        for (int i = 0; i < 7; i++)
        {
            var day = monday.AddDays(i);
            data.Add(revenues.GetValueOrDefault(day, 0m));
        }

        return new RevenueChartDto(labels, data);
    }

    private async Task<RevenueChartDto> GetMonthlyRevenueAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var monthStart = new DateTimeOffset(
            now.Year,
            now.Month,
            1,
            0,
            0,
            0,
            TimeSpan.Zero);

        var nextMonth = monthStart.AddMonths(1);

        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(x =>
                x.BookingStatus == BookingStatus.Confirmed &&
                x.ConfirmedAt >= monthStart &&
                x.ConfirmedAt < nextMonth)
            .Select(x => new
            {
                Day = x.ConfirmedAt!.Value.Day,
                x.TotalPrice
            })
            .ToListAsync(ct);

        var labels = new List<string>
        {
            "Tuần 1", "Tuần 2", "Tuần 3", "Tuần 4", "Tuần 5"
        };

        var data = new List<decimal>();

        for (int week = 0; week < 5; week++)
        {
            var fromDay = week * 7 + 1;
            var toDay = week == 4
                ? DateTime.DaysInMonth(now.Year, now.Month)
                : (week + 1) * 7;

            data.Add(bookings
                .Where(x => x.Day >= fromDay && x.Day <= toDay)
                .Sum(x => x.TotalPrice));
        }

        return new RevenueChartDto(labels, data);
    }

    private async Task<RevenueChartDto> GetYearlyRevenueAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var yearStart = new DateTimeOffset(
            now.Year,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.Zero);

        var nextYear = yearStart.AddYears(1);

        var revenues = await _dbContext.Bookings
            .AsNoTracking()
            .Where(x =>
                x.BookingStatus == BookingStatus.Confirmed &&
                x.ConfirmedAt >= yearStart &&
                x.ConfirmedAt < nextYear)
            .GroupBy(x => x.ConfirmedAt!.Value.Month)
            .Select(g => new
            {
                Month = g.Key,
                Revenue = g.Sum(x => x.TotalPrice)
            })
            .ToDictionaryAsync(x => x.Month, x => x.Revenue, ct);

        var labels = Enumerable.Range(1, 12)
            .Select(i => $"T{i}")
            .ToList();

        var data = Enumerable.Range(1, 12)
            .Select(month => revenues.GetValueOrDefault(month, 0m))
            .ToList();

        return new RevenueChartDto(labels, data);
    }
}
