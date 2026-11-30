using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.ToTable("seats");

        builder.ConfigureBaseEntity();

        builder.Property(x => x.SeatCode)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Row)
            .IsRequired();

        builder.Property(x => x.Column)
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => new { x.ScreenId, x.SeatCode })
            .IsUnique();

        builder.HasIndex(x => new { x.ScreenId, x.Row, x.Column })
            .IsUnique();
    }
}