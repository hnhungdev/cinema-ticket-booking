namespace CinemaTicketBooking.Application.Features.Concessions.Commands;

public sealed record DeleteConcessionCommand(Guid Id) : ICommand;

public class DeleteConcessionValidator : AbstractValidator<DeleteConcessionCommand>
{
    public DeleteConcessionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Concession ID is required.");
    }
}

public class DeleteConcessionHandler(IUnitOfWork uow) : ICommandHandler<DeleteConcessionCommand>
{
    public async Task Handle(DeleteConcessionCommand command, CancellationToken ct)
    {
        var concession = await uow.Concessions.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Concession with ID {command.Id} not found.");

        uow.Concessions.Remove(concession);

        await uow.SaveChangesAsync(ct);
    }
}
