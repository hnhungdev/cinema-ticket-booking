using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class BookingConcessionConfiguration : IEntityTypeConfiguration<BookingConcession>
{
    public void Configure(EntityTypeBuilder<BookingConcession> builder)
    {
        builder.ToTable("booking_concessions");

        builder.ConfigureBaseEntity();

        builder.Property(x => x.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(x => x.TotalPrice)
            .HasPrecision(18, 2);

        builder.HasIndex(x => new
        {
            x.BookingId,
            x.ConcessionId
        })
        .IsUnique();
    }  
}