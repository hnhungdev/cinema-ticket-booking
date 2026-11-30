namespace CinemaTicketBooking.Application.Features.Screens.Commands;

public sealed record DeactivateScreenSeatCommand(Guid ScreenId, Guid SeatId) : ICommand;

public class DeactivateScreenSeatCommandValidator : AbstractValidator<DeactivateScreenSeatCommand>
{
    public DeactivateScreenSeatCommandValidator()
    {
        RuleFor(x => x.ScreenId)
            .NotEmpty()
            .WithMessage("Screen ID is required.");

        RuleFor(x => x.SeatId)
            .NotEmpty()
            .WithMessage("Seat ID is required.");
    }
}

public sealed class DeactivateScreenSeatCommandHandler(IUnitOfWork uow) : ICommandHandler<DeactivateScreenSeatCommand>
{
    public async Task Handle(DeactivateScreenSeatCommand command, CancellationToken ct)
    {
        var screen = await uow.Screens.GetByIdWithSeatAsync(command.ScreenId, command.SeatId, ct)
            ?? throw new NotFoundException($"Screen with ID '{command.ScreenId}' not found.");

        screen.DeactivateSeat(command.SeatId);

        await uow.SaveChangesAsync(ct);
    }
}