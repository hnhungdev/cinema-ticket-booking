namespace CinemaTicketBooking.Application.Features.Bookings.Commands;

public sealed record CheckInBookingCommand(string Code) : ICommand;

public sealed class CheckInBookingValidator : AbstractValidator<CheckInBookingCommand>
{
    public CheckInBookingValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("Check-in or booking code is required.");
    }
}

public sealed class CheckInBookingHandler(IUnitOfWork uow)
    : ICommandHandler<CheckInBookingCommand>
{
    public async Task Handle(
        CheckInBookingCommand command,
        CancellationToken ct)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        var booking = await uow.Bookings.GetByCheckInCodeAsync(code, ct)
            ?? throw new NotFoundException("Booking for the provided check-in code was not found.");

        booking.CheckIn();

        await uow.SaveChangesAsync(ct);
    }
}
