using CinemaTicketBooking.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Storage;

namespace CinemaTicketBooking.Infrastructure.Persistence;

public class EFUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext context;
    private IDbContextTransaction? transaction;

    public ICinemaRepository Cinemas {get; }

    public IMovieRepository Movies {get; }

    public IScreenRepository Screens {get; }

    public IShowTimeRepository ShowTimes {get; }

    public IConcessionRepository Concessions {get; }

    public IPricingPolicyRepository PricingPolicies {get; }

    public IBookingRepository Bookings {get; }

    public EFUnitOfWork(AppDbContext context,
        ICinemaRepository cinemaRepository,
        IMovieRepository movieRepository,
        IScreenRepository screenRepository,
        IShowTimeRepository showTimeRepository,
        IConcessionRepository concessionRepository,
        IPricingPolicyRepository pricingPolicyRepository,
        IBookingRepository bookingRepository)
    {
        this.context = context;
        Cinemas = cinemaRepository;
        Movies = movieRepository;
        Screens = screenRepository;
        ShowTimes = showTimeRepository;
        Concessions = concessionRepository;
        PricingPolicies = pricingPolicyRepository;
        Bookings = bookingRepository;
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (transaction != null)
            return;

        transaction = await context.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        try
        {
            await context.SaveChangesAsync(ct);
            if (transaction != null)
                await transaction.CommitAsync(ct);
        }
        catch
        {
            await RollbackTransactionAsync(ct);
            throw;
        }
        finally
        {
            if (transaction != null)
            {
                await transaction.DisposeAsync();
                transaction = null;
            }
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (transaction != null)
        {
            await transaction.RollbackAsync(ct);
            await transaction.DisposeAsync();
            transaction = null;
        }
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => context.SaveChangesAsync(ct);

}
