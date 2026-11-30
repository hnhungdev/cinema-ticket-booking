namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record DeleteShowTimeCommand(Guid Id) : ICommand;

public class DeleteShowTimeValidator : AbstractValidator<DeleteShowTimeCommand>
{
    public DeleteShowTimeValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("ShowTime ID is required.");
    }
}

public class DeleteShowTimeCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeleteShowTimeCommand>
{
    public async Task Handle(DeleteShowTimeCommand command, CancellationToken ct)
    {
        var showTime = await uow.ShowTimes.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Showtime with ID '{command.Id}' not found.");

        if (!showTime.IsUpcoming)
            throw new ClientValidationException("Cannot delete a showtime that has already started.");

        var hasBookings = await uow.Bookings.ExistsByShowTimeIdAsync(command.Id, ct);

        if (hasBookings)
            throw new ClientValidationException("Cannot delete showtime with existing bookings.");

        uow.ShowTimes.Remove(showTime);

        await uow.SaveChangesAsync(ct);
    }
}