using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Common.Options;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record LockShowTimeSeatsCommand(Guid Id, List<Guid> SeatIds, Guid UserId) : ICommand
{
    internal const int MaxSeatsPerBooking = 8;
}

public class LockShowTimeSeatsValidator : AbstractValidator<LockShowTimeSeatsCommand>
{
    public LockShowTimeSeatsValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Showtime ID is required.");

        RuleFor(x => x.SeatIds)
            .NotEmpty()
            .WithMessage("Seat IDs are required.")
            .Must(x => x != null && x.Count > 0 && x.Count <= LockShowTimeSeatsCommand.MaxSeatsPerBooking)
            .WithMessage(
                $"You can lock between 1 and {LockShowTimeSeatsCommand.MaxSeatsPerBooking} seats at a time.");
    }
}

public class LockShowTimeSeatsCommandHandler(
    IUnitOfWork uow,
    BookingTimingOptions timingOptions) : ICommandHandler<LockShowTimeSeatsCommand>
{
    private readonly BookingTimingOptions _timingOptions = timingOptions;

    public async Task Handle(LockShowTimeSeatsCommand command, CancellationToken ct)
    {
        var distinctSeatIds = command.SeatIds.Distinct().ToList();
        var now = DateTimeOffset.UtcNow;

        var activeLockCount = await uow.ShowTimes.CountActiveLockedSeatsByUserAsync(
            command.Id,
            command.UserId,
            now,
            excludeSeatIds: distinctSeatIds,
            ct);

        if (activeLockCount + distinctSeatIds.Count > LockShowTimeSeatsCommand.MaxSeatsPerBooking)
        {
            throw new ClientValidationException(
                $"You can select and hold up to {LockShowTimeSeatsCommand.MaxSeatsPerBooking} seats per booking.");
        }

        var showTime = await uow.ShowTimes.GetByIdWithSeatsAsync(command.Id, distinctSeatIds, ct)
            ?? throw new NotFoundException($"Showtime with ID '{command.Id}' not found.");

        var selectedSeats = showTime.Seats.Where(s => distinctSeatIds.Contains(s.Id)).ToList();
        if (selectedSeats.Count != distinctSeatIds.Count)
            throw new ClientValidationException("One or more selected seats were not found.");

        showTime.LockSeats(
            distinctSeatIds,
            command.UserId,
            now.AddMinutes(_timingOptions.SeatSelectionHoldMinutes));

        await uow.SaveChangesAsync(ct);
    }
}
