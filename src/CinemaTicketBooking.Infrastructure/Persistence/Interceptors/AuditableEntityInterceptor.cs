using CinemaTicketBooking.Application.Abstractions.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CinemaTicketBooking.Infrastructure.Persistence.Interceptors;

public sealed class AuditableEntityInterceptor(ICurrentUser currentUser) : SaveChangesInterceptor
{
    private string CurrentActor =>
        currentUser.IsAuthenticated
            ? currentUser.UserId.ToString()
            : "system";

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken ct = default)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        foreach (var entry in context.ChangeTracker.Entries<AggregateRoot>())
        {
            if (entry.State == EntityState.Added)
            {
                // For new entities, set both created and modified timestamps
                entry.Entity.CreatedAt = DateTimeOffset.UtcNow;
                entry.Entity.CreatedBy = CurrentActor;
            }
            else if (entry.State == EntityState.Modified || entry.HasChangedOwnedEntities())
            {
                // For existing entities, only update the modified timestamp
                entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
                entry.Entity.UpdatedBy = CurrentActor;
            }
        }
    }
}

public static class AuditableEntityInterceptorExtensions
{

    /// <summary>
    /// Checks if an entity has changed complex properties (value objects in EF Core 8+)
    /// </summary>
    public static bool HasChangedComplexProperties(this EntityEntry entry) =>
        entry.ComplexProperties.Any(cp => cp.IsModified);

    /// <summary>
    /// Legacy method for backward compatibility - checks for both owned entities and complex properties
    /// </summary>
    public static bool HasChangedOwnedEntities(this EntityEntry entry) =>
        // Check for owned entities (legacy approach)
        entry.References.Any(r =>
            r.TargetEntry != null &&
            r.TargetEntry.Metadata.IsOwned() &&
            (r.TargetEntry.State == EntityState.Added || r.TargetEntry.State == EntityState.Modified)) ||
        // Check for complex properties (EF Core 8+ approach)
        entry.ComplexProperties.Any(cp => cp.IsModified);
}
