using CinemaTicketBooking.Application.Features.Bookings.Commands;

namespace CinemaTicketBooking.Api.BackgroundJobs;

public sealed class ExpirePendingBookingsBackgroundJob(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<ExpirePendingBookingsBackgroundJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Expire Pending Bookings Background Service started.");

        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = serviceScopeFactory.CreateAsyncScope();

                var sender = scope.ServiceProvider.GetRequiredService<ISender>();

                await sender.Send(
                    new ExpirePendingBookingsCommand(),
                    stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "An error occurred while expiring pending bookings.");
            }
        }

        logger.LogInformation(
            "Expire Pending Bookings Background Service stopped.");
    }
}