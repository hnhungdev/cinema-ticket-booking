using CinemaTicketBooking.Application.Features.ShowTimes.Commands;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Queries;

public sealed record ValidateSeatSelectionQuery(
    Guid ShowTimeId,
    List<Guid> SeatIds,
    Guid UserId) : IQuery<SeatValidationResultDto>;

public sealed record SeatValidationResultDto(
    bool IsValid,
    string? Message = null);

public class ValidateSeatSelectionQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ValidateSeatSelectionQuery, SeatValidationResultDto>
{
    public async Task<SeatValidationResultDto> Handle(ValidateSeatSelectionQuery query, CancellationToken ct)
    {
        if (query.SeatIds is null)
        {
            return new SeatValidationResultDto(false, "Select at least one seat.");
        }

        var distinctSeatIds = query.SeatIds.ToHashSet();

        if (distinctSeatIds.Count == 0)
        {
            return new SeatValidationResultDto(false, "Select at least one seat.");
        }

        if (distinctSeatIds.Count > LockShowTimeSeatsCommand.MaxSeatsPerBooking)
        {
            return new SeatValidationResultDto(
                false,
                $"You can select up to {LockShowTimeSeatsCommand.MaxSeatsPerBooking} seats per booking.");
        }

        var showTime = await uow.ShowTimes.GetByIdWithAllSeatsAsync(query.ShowTimeId, ct)
            ?? throw new NotFoundException($"Showtime with ID '{query.ShowTimeId}' was not found.");

        var requestedSeats = showTime.Seats.Where(s => distinctSeatIds.Contains(s.Id)).ToList();
        if (requestedSeats.Count != distinctSeatIds.Count)
        {
            return new SeatValidationResultDto(
                false,
                "One or more selected seats do not belong to this showtime.");
        }

        var now = DateTimeOffset.UtcNow;
        if (requestedSeats.Any(seat =>
                seat.BookingId is not null ||
                (seat.Status != ShowTimeSeatStatus.Available &&
                 (seat.Status != ShowTimeSeatStatus.Locked ||
                  seat.LockedBy != query.UserId ||
                  seat.LockedUntil is null ||
                  seat.LockedUntil <= now))))
        {
            return new SeatValidationResultDto(
                false,
                "One or more selected seats are no longer available.");
        }

        try
        {
            showTime.ValidateContiguousSeats(distinctSeatIds);
        }
        catch (DomainException ex)
        {
            return new SeatValidationResultDto(false, ex.Message);
        }

        try
        {
            showTime.ValidateOrphanSeats(distinctSeatIds);
        }
        catch (DomainException ex)
        {
            return new SeatValidationResultDto(false, ex.Message);
        }

        return new SeatValidationResultDto(true, "Seat selection is valid.");
    }
}
