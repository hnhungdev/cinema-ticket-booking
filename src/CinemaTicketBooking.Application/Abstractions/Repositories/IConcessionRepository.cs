using CinemaTicketBooking.Domain.Entities;

namespace CinemaTicketBooking.Application.Abstractions.Repositories;

public interface IConcessionRepository : IRepository<Concession>
{
    Task<List<Concession>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}
