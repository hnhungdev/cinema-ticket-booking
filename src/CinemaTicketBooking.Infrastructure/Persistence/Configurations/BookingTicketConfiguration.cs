using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class BookingTicketConfiguration : IEntityTypeConfiguration<BookingTicket>
{
    public void Configure(EntityTypeBuilder<BookingTicket> builder)
    {
        builder.ToTable("booking_tickets");

        builder.ConfigureBaseEntity();

        builder.Property(x => x.Price)
            .HasPrecision(18, 2);

        builder.HasIndex(x => new
        {
            x.BookingId,
            x.ShowTimeSeatId
        })
        .IsUnique();
    }
}
