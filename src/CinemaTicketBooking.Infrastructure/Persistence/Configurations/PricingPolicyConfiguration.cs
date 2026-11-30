using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class PricingPolicyConfiguration : IEntityTypeConfiguration<PricingPolicy>
{
    public void Configure(EntityTypeBuilder<PricingPolicy> builder)
    {
        builder.ToTable("pricing_policies");
        
        builder.ConfigureAggregateRoot();

        builder.Property(x => x.BasePrice)
            .HasPrecision(18, 2);

        builder.Property(x => x.ScreenCoefficient)
            .HasPrecision(3, 2)
            .HasDefaultValue(1.0m);

        builder.Property(x => x.SeatCoefficient)
            .HasPrecision(3, 2)
            .HasDefaultValue(1.0m);
            
        builder.Property(x => x.WeekendCoefficient)
            .HasPrecision(3, 2)
            .HasDefaultValue(1.0m);

        builder.HasIndex(x => new { x.CinemaId, x.ScreenType, x.SeatType })
            .IsUnique();
    }
}
