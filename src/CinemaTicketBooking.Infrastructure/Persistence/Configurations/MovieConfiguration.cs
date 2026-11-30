using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class MovieConfiguration : IEntityTypeConfiguration<Movie>
{
    public void Configure(EntityTypeBuilder<Movie> builder)
    {
        builder.ToTable("movies");
        
        builder.ConfigureAggregateRoot();

        builder.HasIndex(x => x.ReleaseDate);

        builder.HasIndex(x => x.Name)
            .IsUnique();

        builder.HasIndex(x => x.Genre);
    }
}
