using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence;

public class ShowTimeRepository(AppDbContext db) : BaseRepository<ShowTime>(db), IShowTimeRepository
{
    public async Task<ShowTime?> GetByIdWithSeatAsync(Guid showTimeId, Guid seatId, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(st => st.Seats.Where(s => s.Id == seatId))
            .FirstOrDefaultAsync(st => st.Id == showTimeId, ct);
    }

    public async Task<ShowTime?> GetByIdWithAllSeatsAsync(Guid showTimeId, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(st => st.Seats)
            .FirstOrDefaultAsync(st => st.Id == showTimeId, ct);
    }

    public async Task<ShowTime?> GetByIdWithSeatsAsync(Guid showTimeId, List<Guid> seatIds, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(st => st.Seats.Where(s => seatIds.Contains(s.Id)))
            .FirstOrDefaultAsync(st => st.Id == showTimeId, ct);
    }

    public async Task<List<ShowTime>> GetByIdsWithSeatsAsync(
        List<Guid> showTimeIds,
        List<Guid> seatIds,
        CancellationToken ct = default)
    {
        if (showTimeIds.Count == 0 || seatIds.Count == 0)
            return [];

        return await _dbSet
            .Where(st => showTimeIds.Contains(st.Id))
            .Include(st => st.Seats.Where(s => seatIds.Contains(s.Id)))
            .ToListAsync(ct);
    }

    public async Task<List<ShowTime>> GetWithExpiredLockedSeatsAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        return await _dbSet
            .Where(x => x.Seats.Any(s =>
                s.Status == ShowTimeSeatStatus.Locked &&
                s.LockedUntil <= now))
            .Include(x => x.Seats.Where(s =>
                s.Status == ShowTimeSeatStatus.Locked &&
                s.LockedUntil <= now))
            .ToListAsync(ct);
    }

    public async Task<int> CountActiveLockedSeatsByUserAsync(
        Guid showTimeId,
        Guid userId,
        DateTimeOffset now,
        IEnumerable<Guid>? excludeSeatIds = null,
        CancellationToken ct = default)
    {
        var query = _db.ShowTimeSeats
            .Where(s =>
                s.ShowTimeId == showTimeId &&
                s.LockedBy == userId &&
                s.Status == ShowTimeSeatStatus.Locked &&
                s.LockedUntil > now);

        if (excludeSeatIds != null)
        {
            var excludeList = excludeSeatIds.ToList();
            if (excludeList.Count > 0)
            {
                query = query.Where(s => !excludeList.Contains(s.Id));
            }
        }

        return await query.CountAsync(ct);
    }

    public async Task<bool> ExistsConflictAsync(Guid screenId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken ct = default)
    {
        return await _dbSet.AnyAsync(
            st =>
                st.ScreenId == screenId &&
                st.StartAt < endAt &&
                startAt < st.EndAt,
            ct);
    }

    public async Task<bool> ExistsByMovieIdAsync(Guid movieId, CancellationToken ct = default)
    {
        return await _dbSet
            .AnyAsync(x => x.MovieId == movieId, ct);
    }
}
