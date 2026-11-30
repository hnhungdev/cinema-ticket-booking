namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record ReleaseExpiredSeatsCommand : ICommand;

public class ReleaseExpiredSeatsCommandHandler(IUnitOfWork uow) 
    : ICommandHandler<ReleaseExpiredSeatsCommand>
{
    public async Task Handle(ReleaseExpiredSeatsCommand command, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var showTimes = await uow.ShowTimes.GetWithExpiredLockedSeatsAsync(now, ct);

        if (showTimes.Count == 0)
            return;

        foreach (var showTime in showTimes)
        {
            showTime.ReleaseExpiredSeats(now);
        }

        await uow.SaveChangesAsync(ct);
    }
}