namespace CinemaTicketBooking.Application.Features.Concessions.Commands;

public sealed record DeactivateConcessionCommand(Guid Id) : ICommand;

public class DeactivateConcessionValidator : AbstractValidator<DeactivateConcessionCommand>
{
    public DeactivateConcessionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Concession ID is required.");
    }
}

public class DeactivateConcessionCommandHandler(IUnitOfWork uow) : ICommandHandler<DeactivateConcessionCommand>
{
    public async Task Handle(DeactivateConcessionCommand command, CancellationToken ct)
    {
        var concession = await uow.Concessions.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Concession with ID '{command.Id}' not found.");

        concession.Deactivate();

        await uow.SaveChangesAsync(ct);
    }
}