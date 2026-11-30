namespace CinemaTicketBooking.Application.Features.Cinemas.Commands;

public sealed record DeactivateCinemaCommand(Guid CinemaId) : ICommand;

public class DeactivateCinemaCommandValidator : AbstractValidator<DeactivateCinemaCommand>
{
    public DeactivateCinemaCommandValidator()
    {
        RuleFor(x => x.CinemaId)
            .NotEmpty()
            .WithMessage("Cinema ID is required.");
    }
}

public class DeactivateCinemaCommandHandler(IUnitOfWork uow) : ICommandHandler<DeactivateCinemaCommand>
{
    public async Task Handle(DeactivateCinemaCommand command, CancellationToken ct)
    {
        var cinema = await uow.Cinemas.GetByIdAsync(command.CinemaId, ct)
            ?? throw new NotFoundException($"Cinema with ID '{command.CinemaId}' not found.");

        cinema.Deactivate();

        await uow.SaveChangesAsync(ct);
    }
}