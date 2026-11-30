namespace CinemaTicketBooking.Application.Features.Concessions.Commands;

public sealed record ActivateConcessionCommand(Guid Id) : ICommand;

public class ActivateConcessionValidator : AbstractValidator<ActivateConcessionCommand>
{
    public ActivateConcessionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Concession ID is required.");
    }
}

public class ActivateConcessionCommandHandler(IUnitOfWork uow) : ICommandHandler<ActivateConcessionCommand>
{
    public async Task Handle(ActivateConcessionCommand command, CancellationToken ct)
    {
        var concession = await uow.Concessions.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Concession with ID '{command.Id}' not found.");

        concession.Activate();

        await uow.SaveChangesAsync(ct);
    }
}