namespace CinemaTicketBooking.Domain.Entities;

public class BookingTicket : BaseEntity
{
    public Guid ShowTimeSeatId { get; private set; }

    public Guid BookingId { get; private set; }

    public string SeatCode { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public int Row { get; private set; }

    public int Column { get; private set; }

    public static BookingTicket Create(
        Guid showTimeSeatId,
        Guid bookingId,
        string seatCode,
        decimal price,
        int row,
        int column)
    {
        if (showTimeSeatId == Guid.Empty)
            throw new DomainException("ShowTime seat ID is required.");

        if (bookingId == Guid.Empty)
            throw new DomainException("Booking ID is required.");

        if (string.IsNullOrWhiteSpace(seatCode))
            throw new DomainException("Seat code is required.");

        if (price <= 0)
            throw new DomainException("Booking seat price must be positive.");

        if (row <= 0)
            throw new DomainException("Row must be greater than zero.");

        if (column <= 0)
            throw new DomainException("Column must be greater than zero.");

        var bookingTicket = new BookingTicket
        {
            ShowTimeSeatId = showTimeSeatId,
            BookingId = bookingId,
            SeatCode = seatCode,
            Price = price,
            Row = row,
            Column = column
        };
                
        return bookingTicket;
    }
}