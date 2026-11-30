namespace CinemaTicketBooking.Application.Features.Bookings.Commands;

public sealed record AdminCancelBookingCommand(Guid Id) : ICommand;

public sealed class AdminCancelBookingValidator : AbstractValidator<AdminCancelBookingCommand>
{
    public AdminCancelBookingValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Booking ID is required.");
    }
}

public sealed class AdminCancelBookingHandler(IUnitOfWork uow)
    : ICommandHandler<AdminCancelBookingCommand>
{
    public async Task Handle(AdminCancelBookingCommand command, CancellationToken ct)
    {
        var booking = await uow.Bookings.GetByIdWithTicketsAsync(command.Id, ct)
            ?? throw new NotFoundException($"Booking with ID '{command.Id}' was not found.");

        booking.Cancel();
        booking.CancelPendingPaymentAttempt();

        var seatIds = booking.BookingTickets
            .Select(x => x.ShowTimeSeatId)
            .ToList();

        var showTime = await uow.ShowTimes.GetByIdWithSeatsAsync(booking.ShowTimeId, seatIds, ct);
        if (showTime is not null)
        {
            showTime.ReleaseSeatsForBookingIfLocked(seatIds, booking.UserId, booking.Id);
        }

        await uow.SaveChangesAsync(ct);
    }
}