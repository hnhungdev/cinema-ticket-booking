using CinemaTicketBooking.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class ShowTimeConfiguration : IEntityTypeConfiguration<ShowTime>
{
    public void Configure(EntityTypeBuilder<ShowTime> builder)
    {
        builder.ToTable("show_times");

        builder.ConfigureAggregateRoot();

        builder.HasMany(x => x.Seats)
            .WithOne()
            .HasForeignKey(x => x.ShowTimeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Seats)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new
        {
            x.ShowDate,
            x.CinemaId,
            x.StartAt
        });

        builder.HasIndex(x => x.MovieStartAt);

        builder.HasIndex(x => new
        {
            x.MovieId,
            x.MovieStartAt
        });
    }
}
