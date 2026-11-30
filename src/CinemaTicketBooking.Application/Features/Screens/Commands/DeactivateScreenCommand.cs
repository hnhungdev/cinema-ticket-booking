namespace CinemaTicketBooking.Application.Features.Screens.Commands;

public sealed record DeactivateScreenCommand(Guid Id) : ICommand;

public class DeactivateScreenCommandValidator : AbstractValidator<DeactivateScreenCommand>
{
    public DeactivateScreenCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Screen ID is required.");
    }
}

public sealed class DeactivateScreenCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeactivateScreenCommand>
{
    public async Task Handle(DeactivateScreenCommand command, CancellationToken ct)
    {
        var screen = await uow.Screens.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Screen with ID '{command.Id}' not found.");

        screen.Deactivate();

        await uow.SaveChangesAsync(ct);
    }
}