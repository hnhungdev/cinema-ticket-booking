namespace CinemaTicketBooking.Application.Features.Cinemas.Commands;

public sealed record ActivateCinemaCommand(Guid CinemaId) : ICommand;

public class ActivateCinemaCommandValidator : AbstractValidator<ActivateCinemaCommand>
{
    public ActivateCinemaCommandValidator()
    {
        RuleFor(x => x.CinemaId)
            .NotEmpty()
            .WithMessage("Cinema ID is required.");
    }
}

public class ActivateCinemaCommandHandler(IUnitOfWork uow) : ICommandHandler<ActivateCinemaCommand>
{
    public async Task Handle(ActivateCinemaCommand command, CancellationToken ct)
    {
        var cinema = await uow.Cinemas.GetByIdAsync(command.CinemaId, ct)
            ?? throw new NotFoundException($"Cinema with ID '{command.CinemaId}' not found.");

        cinema.Activate();

        await uow.SaveChangesAsync(ct);
    }
}