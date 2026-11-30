using CinemaTicketBooking.Application.Features.ShowTimes.Commands;

namespace CinemaTicketBooking.Api.BackgroundJobs;

public sealed class ReleaseExpiredSeatsBackgroundJob(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<ReleaseExpiredSeatsBackgroundJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Release Expired Seats Background Service started.");

        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = serviceScopeFactory.CreateAsyncScope();

                var sender = scope.ServiceProvider.GetRequiredService<ISender>();

                await sender.Send(
                    new ReleaseExpiredSeatsCommand(),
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
                    "An error occurred while releasing expired seats.");
            }
        }

        logger.LogInformation(
            "Release Expired Seats Background Service stopped.");
    }
}