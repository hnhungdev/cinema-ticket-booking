namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record ReleaseShowTimeSeatsCommand(Guid Id, List<Guid> SeatIds, Guid UserId) : ICommand;

public class ReleaseShowTimeSeatsValidator : AbstractValidator<ReleaseShowTimeSeatsCommand>
{
    public ReleaseShowTimeSeatsValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Showtime ID is required.");

        RuleFor(x => x.SeatIds)
            .NotEmpty()
            .WithMessage("Seat IDs are required.");
    }
}

public class ReleaseShowTimeSeatsCommandHandler(IUnitOfWork uow) : ICommandHandler<ReleaseShowTimeSeatsCommand>
{
    public async Task Handle(ReleaseShowTimeSeatsCommand command, CancellationToken ct)
    {
        var distinctSeatIds = command.SeatIds.Distinct().ToList();

        var showTime = await uow.ShowTimes.GetByIdWithSeatsAsync(command.Id, distinctSeatIds, ct)
            ?? throw new NotFoundException($"Showtime with ID '{command.Id}' not found.");

        showTime.ReleaseSeatsIfLocked(distinctSeatIds, command.UserId);

        await uow.SaveChangesAsync(ct);
    }
}
