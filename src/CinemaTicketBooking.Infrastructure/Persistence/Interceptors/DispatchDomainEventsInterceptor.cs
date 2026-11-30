using CinemaTicketBooking.Domain.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CinemaTicketBooking.Infrastructure.Persistence.Interceptors;

public class DispatchDomainEventsInterceptor(IMediator mediator) : SaveChangesInterceptor
{
    private readonly List<IDomainEvent> _pendingEvents = [];

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken ct = default)
    {
        CollectDomainEvents(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        DispatchCollectedEventsAsync().GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken ct = default)
    {
        await DispatchCollectedEventsAsync();
        return await base.SavedChangesAsync(eventData, result, ct);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken ct = default)
    {
        _pendingEvents.Clear();
        return base.SaveChangesFailedAsync(eventData, ct);
    }

    private void CollectDomainEvents(DbContext? context)
    {
        if (context == null) return;

        var aggregates = context.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(a => a.Entity.Events.Any())
            .Select(a => a.Entity)
            .ToList();

        var events = aggregates
            .SelectMany(a => a.Events)
            .ToList();

        aggregates.ForEach(a => a.ClearDomainEvents());

        _pendingEvents.AddRange(events);
    }

    private async Task DispatchCollectedEventsAsync()
    {
        if (_pendingEvents.Count == 0) return;

        var eventsToDispatch = _pendingEvents.ToList();
        _pendingEvents.Clear();

        foreach (var domainEvent in eventsToDispatch)
        {
            await mediator.Publish(domainEvent);
        }
    }
}
