namespace CinemaTicketBooking.Application.Abstractions.Repositories;

public interface IRepository<TEntity> where TEntity : class
{
    void Add(TEntity entity);
    void AddRange(IEnumerable<TEntity> entities);
    void Remove(TEntity entity);
    void RemoveRange(IEnumerable<TEntity> entities);
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
}