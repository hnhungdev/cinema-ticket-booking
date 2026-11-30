namespace CinemaTicketBooking.Application.Features.Screens.Commands;

public sealed record ActivateScreenCommand(Guid Id) : ICommand;

public class ActivateScreenCommandValidator : AbstractValidator<ActivateScreenCommand>
{
    public ActivateScreenCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Screen ID is required.");
    }
}

public sealed class ActivateScreenCommandHandler(IUnitOfWork uow) : ICommandHandler<ActivateScreenCommand>
{
    public async Task Handle(ActivateScreenCommand command, CancellationToken ct)
    {
        var screen = await uow.Screens.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Screen with ID '{command.Id}' not found.");

        screen.Activate();

        await uow.SaveChangesAsync(ct);
    }
}
