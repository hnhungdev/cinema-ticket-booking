namespace CinemaTicketBooking.Domain.Entities;

public class Seat : BaseEntity
{
    public Guid ScreenId { get; private set; }

    public string SeatCode { get; private set; } = string.Empty;

    public int Row { get; private set; }

    public int Column { get; private set; }

    public int ColSpan { get; private set; }

    public SeatType Type { get; private set; }

    public bool IsActive { get; private set; }

    public static Seat Create(
        Guid screenId,
        string seatCode,
        int row,
        int column,
        SeatType type)
    {
        if (screenId == Guid.Empty)
            throw new DomainException("Screen ID is required.");

        if (string.IsNullOrWhiteSpace(seatCode))
            throw new DomainException("Seat code cannot be empty.");

        if (row <= 0)
            throw new DomainException("Seat row must be greater than zero.");

        if (column <= 0)
            throw new DomainException("Seat column must be greater than zero.");

        var seat = new Seat
        {
            ScreenId = screenId,
            SeatCode = seatCode,
            Row = row,
            Column = column,
            ColSpan = GetColSpan(type),
            Type = type,
            IsActive = true
        };

        return seat;
    }

    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
    }

    private static int GetColSpan(SeatType type)
    {
        return type switch
        {
            SeatType.Regular => 1,
            SeatType.VIP => 1,
            SeatType.SweetBox => 2,
            _ => throw new DomainException($"Unsupported seat type '{type}'.")
        };
    }
}