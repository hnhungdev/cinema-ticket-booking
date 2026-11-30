using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Abstractions.Notifications;
using CinemaTicketBooking.Application.Common.Constants;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Application.Abstractions;
using CinemaTicketBooking.Infrastructure.Persistence;
using CinemaTicketBooking.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using StackExchange.Redis;
using System.Net.Http.Headers;

namespace CinemaTicketBooking.IntegrationTests.Common;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CinemaTicketBooking_IntegTest;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";
    public const int TestSeatSelectionHoldMinutes = 7;
    public const int TestPaymentSeatHoldMinutes = 18;
    public const int TestPaymentExpirationMinutes = 13;

    public Mock<INotificationSender> NotificationSenderMock { get; } = new();
    public Mock<IFileStorageService> FileStorageMock { get; } = new();
    public Mock<IPaymentService> PaymentServiceMock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Redis:EndPoint"] = "127.0.0.1:6379",
                ["Redis:Password"] = "",
                ["Jwt:Key"] = "VGhpc0lzQVN1cGVyU2VjcmV0SldUS2V5Rm9yU2ltcGxlU3RvcmUyMDI2",
                ["Jwt:Issuer"] = "CinemaTicketBooking",
                ["Jwt:Audience"] = "CinemaTicketBookingClients",
                ["Jwt:AccessTokenMinutes"] = "60",
                ["BookingTimings:SeatSelectionHoldMinutes"] = TestSeatSelectionHoldMinutes.ToString(),
                ["BookingTimings:PaymentSeatHoldMinutes"] = TestPaymentSeatHoldMinutes.ToString(),
                ["BookingTimings:PaymentExpirationMinutes"] = TestPaymentExpirationMinutes.ToString()
            });
        });

        builder.ConfigureServices(services =>
        {
            // Replace AppDbContext to point to LocalDB test database
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>((sp, options) =>
            {
                options.UseSqlServer(ConnectionString);
                options.AddInterceptors(sp.GetServices<Microsoft.EntityFrameworkCore.Diagnostics.ISaveChangesInterceptor>());
            });

            // Mock NotificationSender (no actual emails)
            services.RemoveAll<INotificationSender>();
            services.AddSingleton(NotificationSenderMock.Object);

            // Mock FileStorage (no actual MinIO)
            services.RemoveAll<IFileStorageService>();
            services.AddSingleton(FileStorageMock.Object);

            // Mock Redis multiplexer
            var redisMock = new Mock<IConnectionMultiplexer>();
            var dbMock = new Mock<IDatabase>();
            redisMock.Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(dbMock.Object);
            services.RemoveAll<IConnectionMultiplexer>();
            services.AddSingleton(redisMock.Object);

            // Mock IPaymentServiceFactory to use PaymentServiceMock
            PaymentServiceMock.Setup(p => p.Method).Returns(PaymentMethod.VnPay);
            var paymentFactoryMock = new Mock<IPaymentServiceFactory>();
            paymentFactoryMock.Setup(f => f.GetService(PaymentMethod.VnPay)).Returns(PaymentServiceMock.Object);
            paymentFactoryMock.Setup(f => f.GetService(It.IsAny<PaymentMethod>())).Returns(PaymentServiceMock.Object);
            services.RemoveAll<IPaymentServiceFactory>();
            services.AddSingleton(paymentFactoryMock.Object);
        });
    }

    public HttpClient CreateClientWithAuth(
        Guid userId,
        string email = "testuser@example.com",
        IList<string>? roles = null,
        IEnumerable<string>? permissions = null)
    {
        var client = CreateClient();

        using var scope = Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = email,
            Email = email,
            FullName = "Integration Test User",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var (token, _) = jwtService.GenerateAccessToken(
            user,
            roles ?? new List<string> { "Customer" },
            permissions ?? Enumerable.Empty<string>());

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.ExecuteSqlRawAsync(@"
            DELETE FROM payment_attempts;
            DELETE FROM booking_tickets;
            DELETE FROM booking_concessions;
            DELETE FROM bookings;
            DELETE FROM show_time_seats;
            DELETE FROM show_times;
            DELETE FROM seats;
            DELETE FROM screens;
        ");
    }

    public async Task<(ShowTime ShowTime, ShowTimeSeat Seat)> SeedShowTimeWithSeatsAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cinema = await db.Cinemas.FirstOrDefaultAsync();
        if (cinema is null)
        {
            cinema = Cinema.Create("Test Cinema", "https://example.com/img.jpg", "123 Street");
            db.Cinemas.Add(cinema);
            await db.SaveChangesAsync();
        }

        var screen = Screen.Create(cinema.Id, "TEST-SCREEN-" + Guid.NewGuid().ToString("N")[..8], "[[1,1,1,1],[1,1,1,1]]", ScreenType.TwoD);
        db.Screens.Add(screen);
        await db.SaveChangesAsync();

        var movie = await db.Movies.FirstOrDefaultAsync();
        if (movie is null)
        {
            movie = Movie.Create(
                "Test Movie",
                "Description",
                "https://example.com/movie.jpg",
                "Studio",
                "Director",
                null,
                120,
                MovieGenre.Action,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)));
            db.Movies.Add(movie);
            await db.SaveChangesAsync();
        }

        var policies = await db.PricingPolicies.Where(p => p.CinemaId == cinema.Id).ToListAsync();
        if (policies.Count == 0)
        {
            policies = PricingPolicy.CreateForCinema(
                cinema.Id,
                80_000m,
                1.2m,
                new Dictionary<ScreenType, decimal>
                {
                    [ScreenType.TwoD] = 1.0m,
                    [ScreenType.ThreeD] = 1.3m,
                    [ScreenType.IMAX] = 1.5m
                },
                new Dictionary<SeatType, decimal>
                {
                    [SeatType.Regular] = 1.0m,
                    [SeatType.VIP] = 1.25m,
                    [SeatType.SweetBox] = 2.0m
                }).ToList();

            db.PricingPolicies.AddRange(policies);
            await db.SaveChangesAsync();
        }

        var showTime = ShowTime.Create(
            movie,
            screen,
            DateTimeOffset.UtcNow.AddDays(2),
            policies);

        db.ShowTimes.Add(showTime);
        await db.SaveChangesAsync();

        var seat = showTime.Seats.First();
        return (showTime, seat);
    }

}
