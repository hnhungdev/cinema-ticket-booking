namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record ReleaseShowTimeSeatCommand(Guid Id, Guid SeatId, Guid UserId) : ICommand;

public class ReleaseShowTimeSeatValidator : AbstractValidator<ReleaseShowTimeSeatCommand>
{
    public ReleaseShowTimeSeatValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Showtime ID is required.");

        RuleFor(x => x.SeatId)
            .NotEmpty()
            .WithMessage("Seat ID is required.");
    }
}

public class ReleaseShowTimeSeatCommandHandler(IUnitOfWork uow) : ICommandHandler<ReleaseShowTimeSeatCommand>
{
    public async Task Handle(ReleaseShowTimeSeatCommand command, CancellationToken ct)
    {
        var showTime = await uow.ShowTimes.GetByIdWithSeatAsync(command.Id, command.SeatId, ct)
            ?? throw new NotFoundException($"Showtime with ID '{command.Id}' not found.");

        showTime.ReleaseSeat(command.SeatId, command.UserId);

        await uow.SaveChangesAsync(ct);
    }
}