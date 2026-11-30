using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");
        
        builder.ConfigureAggregateRoot();

        builder.Property(x => x.TicketTotalPrice)
            .HasPrecision(18, 2);

        builder.Property(x => x.ConcessionTotalPrice)
            .HasPrecision(18, 2);

        builder.Property(x => x.TotalPrice)
            .HasPrecision(18, 2);
       
        builder.HasMany(x => x.BookingTickets)
            .WithOne()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.BookingTickets)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.BookingConcessions)
            .WithOne()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.BookingConcessions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.PaymentAttempts)
            .WithOne()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.PaymentAttempts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new
        {
            x.BookingStatus,
            x.PaymentDeadlineAt
        });

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.ShowTimeId);

        builder.HasIndex(x => new
        {
            x.BookingStatus,
            x.ConfirmedAt
        });

        builder.HasIndex(x => x.BookingCode)
            .IsUnique();

        builder.HasIndex(x => x.CheckInCode)
            .IsUnique();
    }
}
