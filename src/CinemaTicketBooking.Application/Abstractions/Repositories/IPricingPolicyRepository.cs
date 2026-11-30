using CinemaTicketBooking.Domain.Entities;

namespace CinemaTicketBooking.Application.Abstractions.Repositories;

public interface IPricingPolicyRepository : IRepository<PricingPolicy>
{
    Task<List<PricingPolicy>> GetByCinemaIdAndScreenTypeAsync(Guid cinemaId, ScreenType screenType, CancellationToken ct = default);

    Task<List<PricingPolicy>> GetByCinemaIdAsync(Guid cinemaId, CancellationToken ct = default);
}
