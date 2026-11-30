using CinemaTicketBooking.Domain.Entities;

namespace CinemaTicketBooking.Application.Abstractions.Repositories;

public interface IScreenRepository : IRepository<Screen>
{
    Task<Screen?> GetByIdWithSeatsAsync(Guid id, CancellationToken ct = default);

    Task<Screen?> GetByIdWithSeatAsync(Guid id, Guid seatId, CancellationToken ct = default);

    Task<bool> ExistsByCodeAsync(Guid cinemaId, string code, Guid? excludingScreenId = null, CancellationToken ct = default);
}
