namespace CinemaTicketBooking.Domain.Entities;

public class BookingConcession : BaseEntity
{
    public Guid BookingId { get; private set; }

    public Guid ConcessionId { get; private set; }

    public string ConcessionName { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal TotalPrice { get; private set; }

    public static BookingConcession Create(
        Guid bookingId,
        Guid concessionId,
        string concessionName,
        decimal unitPrice,
        int quantity)
    {
        if (bookingId == Guid.Empty)
            throw new DomainException("Booking ID is required.");

        if (concessionId == Guid.Empty)
            throw new DomainException("Concession ID is required.");

        if (string.IsNullOrWhiteSpace(concessionName))
            throw new DomainException("Concession name is required.");

        if (unitPrice < 0)
            throw new DomainException("Unit price cannot be negative.");

        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");

        var bookingConcession = new BookingConcession
        {
            BookingId = bookingId,
            ConcessionId = concessionId,
            ConcessionName = concessionName,
            UnitPrice = unitPrice,
            Quantity = quantity,
            TotalPrice = unitPrice * quantity
        };

        return bookingConcession;
    }
}