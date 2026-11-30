using System.Text.Json;
using CinemaTicketBooking.Domain.Constants;

namespace CinemaTicketBooking.Domain.Entities;

public class Screen : AggregateRoot
{
    public Guid CinemaId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string SeatMap { get; private set; } = string.Empty;

    public int RowCount { get; private set; }

    public int ColumnCount { get; private set; }

    public int TotalSeats { get; private set; }

    public ScreenType Type { get; private set; }

    public bool IsActive { get; private set; }

    private readonly List<Seat> _seats = [];

    public IReadOnlyCollection<Seat> Seats => _seats.AsReadOnly();

    private const int MaxRows = 20;
    private const int MaxColumns = 20;

    public static Screen Create(
        Guid cinemaId,
        string code,
        string seatMap,
        ScreenType type)
    {
        if (cinemaId == Guid.Empty)
            throw new DomainException("Cinema ID is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Screen code cannot be empty.");

        var screen = new Screen
        {
            CinemaId = cinemaId,
            Code = code.Trim(),
            SeatMap = seatMap,
            Type = type,
            IsActive = true
        };

        screen.GenerateSeats();

        return screen;
    }

    public void Update(
        string code,
        ScreenType type,
        string seatMap)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Screen code cannot be empty.");

        var trimmedCode = code.Trim();
        if (SeatMap == seatMap)
        {
            Code = trimmedCode;
            Type = type;
            return;
        }

        var candidate = new Screen
        {
            CinemaId = CinemaId,
            Code = trimmedCode,
            SeatMap = seatMap,
            Type = type,
            IsActive = IsActive
        };
        candidate.Id = Id;
        candidate.GenerateSeats();

        Code = candidate.Code;
        SeatMap = candidate.SeatMap;
        RowCount = candidate.RowCount;
        ColumnCount = candidate.ColumnCount;
        TotalSeats = candidate.TotalSeats;
        Type = candidate.Type;
        _seats.Clear();
        _seats.AddRange(candidate.Seats);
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

    public void ActivateSeat(Guid seatId)
    {
        var seat = _seats.FirstOrDefault(x => x.Id == seatId)
            ?? throw new DomainException($"Seat with ID '{seatId}' not found.");

        seat.Activate();
    }

    public void DeactivateSeat(Guid seatId)
    {
        var seat = _seats.FirstOrDefault(x => x.Id == seatId)
            ?? throw new DomainException($"Seat with ID '{seatId}' not found.");

        seat.Deactivate();
    }

    private void GenerateSeats()
    {
        var seatArray = ParseSeatMap();

        ValidateSeatMap(seatArray);

        _seats.Clear();

        RowCount = seatArray.GetLength(0);
        ColumnCount = seatArray.GetLength(1);

        for (int row = 0; row < seatArray.GetLength(0); row++)
        {
            for (int col = 0; col < seatArray.GetLength(1); col++)
            {
                var cell = seatArray[row, col];

                if (cell == SeatMapCellValue.Empty ||
                    cell == SeatMapCellValue.SweetBoxGap)
                {
                    continue;
                }

                var type = (SeatType)cell;

                var rowCode = (char)('A' + row);

                var code = type == SeatType.SweetBox
                    ? $"{rowCode}{col + 1}-{rowCode}{col + 2}"
                    : $"{rowCode}{col + 1}";

                _seats.Add(
                    Seat.Create(Id, code, row + 1, col + 1, type));
            }
        }

        TotalSeats = _seats.Count;

        if (TotalSeats == 0)
            throw new DomainException("Seat map must contain at least one seat.");
    }

    private int[,] ParseSeatMap()
    {
        if (string.IsNullOrWhiteSpace(SeatMap))
            throw new DomainException("Seat map is required.");

        int[][]? array;

        try
        {
            array = JsonSerializer.Deserialize<int[][]>(SeatMap);
        }
        catch(JsonException)
        {
            throw new DomainException("Seat map must be a valid JSON array.");
        }

        if (array == null || array.Length == 0)
            throw new DomainException("Seat map cannot be empty.");

        int rows = array.Length;
        int cols = array[0].Length;

        if (cols == 0)
            throw new DomainException("Seat map must contain at least one column.");

        if (rows > MaxRows)
            throw new DomainException($"Seat map cannot have more than {MaxRows} rows.");

        if (cols > MaxColumns)
            throw new DomainException($"Seat map cannot have more than {MaxColumns} columns.");

        var result = new int[rows, cols];

        for (int row = 0; row < rows; row++)
        {
            if (array[row].Length != cols)
            {
                throw new DomainException(
                    $"Row {row + 1} has different column count.");
            }

            for (int col = 0; col < cols; col++)
            {
                result[row, col] = array[row][col];
            }
        }

        return result;
    }

    private static void ValidateSeatMap(int[,] seatArray)
    {
        for (int row = 0; row < seatArray.GetLength(0); row++)
        {
            for (int col = 0; col < seatArray.GetLength(1); col++)
            {
                int value = seatArray[row, col];

                if (value < SeatMapCellValue.Empty ||
                    value > SeatMapCellValue.SweetBoxGap)
                {
                    throw new DomainException(
                        $"Invalid seat value {value} at row {row + 1}, column {col + 1}.");
                }

                if (value == SeatMapCellValue.SweetBox)
                {
                    ValidateSweetBox(seatArray, row, col);
                }

                if (value == SeatMapCellValue.SweetBoxGap)
                {
                    ValidateSweetBoxGap(seatArray, row, col);
                }
            }
        }
    }

    private static void ValidateSweetBox(int[,] seatArray, int row, int col)
    {
        if (col + 1 >= seatArray.GetLength(1) ||
            seatArray[row, col + 1] != SeatMapCellValue.SweetBoxGap)
        {
            throw new DomainException(
                $"SweetBox at row {row + 1}, column {col + 1} must be followed by SweetBoxGap.");
        }
    }

    private static void ValidateSweetBoxGap(int[,] seatArray, int row, int col)
    {
        if (col == 0 ||
            seatArray[row, col - 1] != SeatMapCellValue.SweetBox)
        {
            throw new DomainException(
                $"SweetBoxGap at row {row + 1}, column {col + 1} must follow SweetBox.");
        }
    }
}
