using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CinemaTicketBooking.Infrastructure.Persistence.Configurations;

public class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        builder.ToTable("payment_attempts");

        builder.ConfigureBaseEntity();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasIndex(x => x.BookingId);

        builder.HasIndex(x => new
        {
            x.BookingId,
            x.Status
        })
        .IsUnique()
        .HasDatabaseName("UX_payment_attempts_booking_id_status_pending")
        .HasFilter("[status] = 0");

        builder.HasIndex(x => x.GatewayTransactionId)
            .IsUnique()
            .HasFilter("[gateway_transaction_id] IS NOT NULL");

    }
}
