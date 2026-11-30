using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class ScreenConfiguration : IEntityTypeConfiguration<Screen>
{
    public void Configure(EntityTypeBuilder<Screen> builder)
    {
        builder.ToTable("screens");

        builder.ConfigureAggregateRoot();

        builder.Property(x => x.CinemaId)
            .IsRequired();

        builder.Property(x => x.Code)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(x => new { x.CinemaId, x.Code })
            .IsUnique();

        builder.Property(x => x.SeatMap)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Metadata
            .FindNavigation(nameof(Screen.Seats))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Seats)
            .WithOne()
            .HasForeignKey(x => x.ScreenId)
            .OnDelete(DeleteBehavior.Cascade);

    }
}
