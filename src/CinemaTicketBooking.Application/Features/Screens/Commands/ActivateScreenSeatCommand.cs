namespace CinemaTicketBooking.Application.Features.Screens.Commands;

public sealed record ActivateScreenSeatCommand(Guid Id, Guid SeatId) : ICommand;

public class ActivateScreenSeatCommandValidator : AbstractValidator<ActivateScreenSeatCommand>
{
    public ActivateScreenSeatCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Screen ID is required.");

        RuleFor(x => x.SeatId)
            .NotEmpty()
            .WithMessage("Seat ID is required.");
    }
}

public sealed class ActivateScreenSeatCommandHandler(IUnitOfWork uow)
    : ICommandHandler<ActivateScreenSeatCommand>
{
    public async Task Handle(ActivateScreenSeatCommand command, CancellationToken ct)
    {
        var screen = await uow.Screens.GetByIdWithSeatAsync(command.Id, command.SeatId, ct)
            ?? throw new NotFoundException($"Screen with ID '{command.Id}' not found.");

        screen.ActivateSeat(command.SeatId);

        await uow.SaveChangesAsync(ct);
    }
}