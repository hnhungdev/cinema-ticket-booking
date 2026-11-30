namespace CinemaTicketBooking.Application.Features.Bookings.Command;

public sealed record CancelBookingCommand(Guid Id, Guid UserId) : ICommand;

public class CancelBookingValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Booking ID is required.");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");
    }
}

public class CancelBookingHandler(IUnitOfWork uow) : ICommandHandler<CancelBookingCommand>
{
    public async Task Handle(CancelBookingCommand command, CancellationToken ct)
    {
        var booking = await uow.Bookings.GetByIdWithTicketsAsync(command.Id, ct)
            ?? throw new NotFoundException($"Booking with ID '{command.Id}' was not found.");

        if (booking.UserId != command.UserId)
            throw new ClientValidationException("Booking is not owned by the user.");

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



