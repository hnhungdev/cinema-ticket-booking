namespace CinemaTicketBooking.Application.Abstractions.Repositories;

public interface IShowTimeRepository : IRepository<ShowTime>
{
    Task<ShowTime?> GetByIdWithSeatAsync(Guid showTimeId, Guid seatId, CancellationToken ct = default);

    Task<ShowTime?> GetByIdWithAllSeatsAsync(Guid showTimeId, CancellationToken ct = default);

    Task<ShowTime?> GetByIdWithSeatsAsync(Guid showTimeId, List<Guid> seatIds, CancellationToken ct = default);

    Task<List<ShowTime>> GetByIdsWithSeatsAsync(
        List<Guid> showTimeIds,
        List<Guid> seatIds,
        CancellationToken ct = default);

    Task<List<ShowTime>> GetWithExpiredLockedSeatsAsync(DateTimeOffset now, CancellationToken ct = default);

    Task<int> CountActiveLockedSeatsByUserAsync(
        Guid showTimeId,
        Guid userId,
        DateTimeOffset now,
        IEnumerable<Guid>? excludeSeatIds = null,
        CancellationToken ct = default);

    Task<bool> ExistsConflictAsync(Guid screenId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken ct = default);

    Task<bool> ExistsByMovieIdAsync(Guid movieId, CancellationToken ct = default);
}
