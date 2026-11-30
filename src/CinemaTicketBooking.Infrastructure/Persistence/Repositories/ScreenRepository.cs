
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence;

public class ScreenRepository(AppDbContext db) : BaseRepository<Screen>(db), IScreenRepository
{
    public Task<Screen?> GetByIdWithSeatsAsync(Guid id, CancellationToken ct = default)
    {
        return _dbSet
            .Include(x => x.Seats)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<Screen?> GetByIdWithSeatAsync(Guid id, Guid seatId, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(s => s.Seats.Where(seat => seat.Id == seatId))
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<bool> ExistsByCodeAsync(Guid cinemaId, string code, Guid? excludingScreenId = null, CancellationToken ct = default)
    {
        return await _dbSet
            .AnyAsync(x => x.CinemaId == cinemaId && x.Code == code && (excludingScreenId == null || x.Id != excludingScreenId), ct);
    }
}
