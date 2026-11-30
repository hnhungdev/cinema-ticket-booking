using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.Domain.Services;

/// <summary>
/// Domain service enforcing the rule that selected seats within the same row must be
/// contiguous (physically adjacent to each other without gaps or scatter).
/// </summary>
public static class ContiguousSeatValidator
{
    /// <summary>
    /// Validates that whenever multiple seats are selected within any given row,
    /// they form a contiguous unbroken sequence of seats.
    /// </summary>
    /// <param name="allSeats">The collection of showtime seats.</param>
    /// <param name="selectedSeatIds">The IDs of the seats being selected/locked.</param>
    public static void Validate(IEnumerable<ShowTimeSeat> allSeats, IEnumerable<Guid> selectedSeatIds)
    {
        var selectedSet = selectedSeatIds.ToHashSet();
        if (selectedSet.Count <= 1)
            return;

        // Filter to only the selected seats from the showtime
        var selectedSeats = allSeats.Where(s => selectedSet.Contains(s.Id)).ToList();
        if (selectedSeats.Count <= 1)
            return;

        // Group selected seats by Row
        var rowGroups = selectedSeats.GroupBy(s => s.Row);

        foreach (var rowGroup in rowGroups)
        {
            var seatsInRow = rowGroup.OrderBy(s => s.Column).ToList();

            // Only rows with 2 or more selected seats need contiguity validation
            if (seatsInRow.Count <= 1)
                continue;

            // Check that each adjacent pair in the row is physically continuous:
            // current.Column + current.ColSpan must equal next.Column
            for (int i = 0; i < seatsInRow.Count - 1; i++)
            {
                var current = seatsInRow[i];
                var next = seatsInRow[i + 1];

                bool isContiguous = (current.Column + current.ColSpan) == next.Column;

                if (!isContiguous)
                {
                    var rowLetter = (char)('A' + current.Row - 1);
                    throw new DomainException(
                        $"Selected seats in row '{rowLetter}' must be contiguous. There is a gap between '{current.SeatCode}' and '{next.SeatCode}'.");
                }
            }
        }
    }
}
