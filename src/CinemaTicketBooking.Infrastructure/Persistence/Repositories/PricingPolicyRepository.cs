using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence;

public class PricingPolicyRepository(AppDbContext db)
    : BaseRepository<PricingPolicy>(db), IPricingPolicyRepository
{
    public Task<List<PricingPolicy>> GetByCinemaIdAndScreenTypeAsync(Guid cinemaId, ScreenType screenType, CancellationToken ct = default)
    {
        return _dbSet
            .AsNoTracking()
            .Where(p => p.ScreenType == screenType
                && (p.CinemaId == cinemaId))
            .ToListAsync(ct);
    }

    public Task<List<PricingPolicy>> GetByCinemaIdAsync(Guid cinemaId, CancellationToken ct = default)
    {
        return _dbSet
            .AsNoTracking()
            .Where(p => p.CinemaId == cinemaId)
            .ToListAsync(ct);
    }
}
