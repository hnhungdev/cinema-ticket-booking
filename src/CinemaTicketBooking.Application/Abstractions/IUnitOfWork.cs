using CinemaTicketBooking.Application.Abstractions.Repositories;

namespace CinemaTicketBooking.Application.Abstractions;

public interface IUnitOfWork
{
    ICinemaRepository Cinemas {get; }

    IMovieRepository Movies {get; }

    IScreenRepository Screens {get; }

    IShowTimeRepository ShowTimes {get; }

    IConcessionRepository Concessions {get; }

    IPricingPolicyRepository PricingPolicies {get; }

    IBookingRepository Bookings {get; }

    Task BeginTransactionAsync(CancellationToken ct = default);

    Task CommitTransactionAsync(CancellationToken ct = default);

    Task RollbackTransactionAsync(CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
