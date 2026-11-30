using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence;

public class ConcessionRepository(AppDbContext db) : BaseRepository<Concession>(db), IConcessionRepository
{
    public Task<List<Concession>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        return _dbSet.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
    }
}
