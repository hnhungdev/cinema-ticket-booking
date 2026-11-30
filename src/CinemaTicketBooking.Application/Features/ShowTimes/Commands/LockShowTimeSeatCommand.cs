using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Common.Options;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record LockShowTimeSeatCommand(Guid Id, Guid SeatId, Guid UserId) : ICommand;

public class LockShowTimeSeatValidator : AbstractValidator<LockShowTimeSeatCommand>
{
    public LockShowTimeSeatValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Showtime ID is required.");

        RuleFor(x => x.SeatId)
            .NotEmpty()
            .WithMessage("Seat ID is required.");
    }
}

public class LockShowTimeSeatCommandHandler(
    IUnitOfWork uow,
    BookingTimingOptions timingOptions) : ICommandHandler<LockShowTimeSeatCommand>
{
    private readonly BookingTimingOptions _timingOptions = timingOptions;

    public async Task Handle(LockShowTimeSeatCommand command, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var activeLockCount = await uow.ShowTimes.CountActiveLockedSeatsByUserAsync(
            command.Id,
            command.UserId,
            now,
            excludeSeatIds: [command.SeatId],
            ct);

        if (activeLockCount >= LockShowTimeSeatsCommand.MaxSeatsPerBooking)
        {
            throw new ClientValidationException(
                $"You can select and hold up to {LockShowTimeSeatsCommand.MaxSeatsPerBooking} seats per booking.");
        }

        var showTime = await uow.ShowTimes.GetByIdWithSeatsAsync(command.Id, [command.SeatId], ct)
            ?? throw new NotFoundException($"Showtime with ID '{command.Id}' not found.");

        var seat = showTime.Seats.FirstOrDefault(s => s.Id == command.SeatId)
            ?? throw new NotFoundException($"Seat with ID '{command.SeatId}' not found.");

        showTime.LockSeat(
            command.SeatId,
            command.UserId,
            now.AddMinutes(_timingOptions.SeatSelectionHoldMinutes));

        await uow.SaveChangesAsync(ct);
    }
}
