using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class ShowTimeSeatConfiguration : IEntityTypeConfiguration<ShowTimeSeat>
{
    public void Configure(EntityTypeBuilder<ShowTimeSeat> builder)
    {
        builder.ToTable("show_time_seats");

        builder.ConfigureBaseEntity();

        builder.Property(x => x.Price).HasPrecision(18, 2).IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.ShowTimeId,
            x.SeatId
        })
        .IsUnique();

        builder.HasIndex(x => new
        {
            x.ShowTimeId,
            x.Status
        });

        builder.HasIndex(x => new
        {
            x.Status,
            x.LockedUntil
        });
    }
}