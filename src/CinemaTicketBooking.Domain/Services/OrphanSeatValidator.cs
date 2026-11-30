using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.Domain.Services;

/// <summary>
/// Domain service preventing seat selections from creating a new isolated single seat
/// in the affected row.
/// </summary>
public static class OrphanSeatValidator
{
    /// <summary>
    /// Validates that selecting the specified seats does not create a new orphan seat,
    /// unless the orphan already existed or it is the final available seat in that row.
    /// </summary>
    /// <param name="allSeats">All seats of the showtime or in the auditorium.</param>
    /// <param name="selectedSeatIds">The IDs of the seats being selected/locked.</param>
    public static void Validate(IEnumerable<ShowTimeSeat> allSeats, IEnumerable<Guid> selectedSeatIds)
    {
        var selectedSet = selectedSeatIds.ToHashSet();
        if (selectedSet.Count == 0)
            return;

        // Group seats by Row (only need to evaluate rows that have at least one seat being selected)
        var seatsByRow = allSeats.GroupBy(s => s.Row);

        foreach (var rowGroup in seatsByRow)
        {
            var rowSeats = rowGroup.OrderBy(s => s.Column).ToList();

            // Check if this row is affected by the current selection
            if (!rowSeats.Any(s => selectedSet.Contains(s.Id)))
                continue;

            CheckRowForCreatedOrphanSeats(rowSeats, selectedSet);
        }
    }

    private static void CheckRowForCreatedOrphanSeats(List<ShowTimeSeat> rowSeats, HashSet<Guid> selectedSet)
    {
        // 1. Contiguous available blocks BEFORE selection
        // The seats the user is currently selecting/booking were available to them prior to this selection
        // (even if temporarily locked by the user during interactive UI seat clicking).
        var blocksBefore = GetAvailableBlocksBeforeSelection(rowSeats, selectedSet);

        // 2. Contiguous available blocks AFTER selection
        // The selected seats are now taken, leaving only the remaining available seats.
        var blocksAfter = GetAvailableBlocksAfterSelection(rowSeats, selectedSet);
        var availableSeatCountAfter = blocksAfter.Sum(block => block.Seats.Count);
        var previouslyOrphanedSeatIds = blocksBefore
            .Where(block => block.TotalSpan == 1)
            .SelectMany(block => block.Seats)
            .Select(seat => seat.Id)
            .ToHashSet();

        // 3. An orphan seat is an available block with total seat span == 1 (a single regular/VIP seat)
        foreach (var block in blocksAfter)
        {
            if (block.TotalSpan == 1)
            {
                var orphanSeat = block.Seats[0];

                bool wasAlreadyOrphan = previouslyOrphanedSeatIds.Contains(orphanSeat.Id);
                bool isLastAvailableSeat = availableSeatCountAfter == 1;
                bool anotherPreviouslyOrphanedSeatRemains = blocksAfter.Any(
                    otherBlock =>
                        otherBlock != block &&
                        otherBlock.Seats.Any(seat => previouslyOrphanedSeatIds.Contains(seat.Id)));

                if (!wasAlreadyOrphan && !isLastAvailableSeat && !anotherPreviouslyOrphanedSeatRemains)
                {
                    throw new DomainException(
                        $"Selecting these seats leaves an isolated single seat at '{orphanSeat.SeatCode}'. Please select it or choose another seat.");
                }
            }
        }
    }

    /// <summary>
    /// Groups physically adjacent available seats into contiguous blocks.
    /// Two seats are adjacent if s1.Column + s1.ColSpan == s2.Column.
    /// </summary>
    private static List<SeatBlock> GetAvailableBlocksBeforeSelection(
        IEnumerable<ShowTimeSeat> rowSeats,
        HashSet<Guid> selectedSet)
    {
        var availableSeats = rowSeats.Where(seat =>
            seat.Status == ShowTimeSeatStatus.Available ||
            (seat.Status == ShowTimeSeatStatus.Locked && selectedSet.Contains(seat.Id)));

        return BuildContiguousBlocks(availableSeats);
    }

    private static List<SeatBlock> GetAvailableBlocksAfterSelection(
        IEnumerable<ShowTimeSeat> rowSeats,
        HashSet<Guid> selectedSet)
    {
        var availableSeats = rowSeats.Where(seat =>
            !selectedSet.Contains(seat.Id) &&
            seat.Status == ShowTimeSeatStatus.Available);

        return BuildContiguousBlocks(availableSeats);
    }

    private static List<SeatBlock> BuildContiguousBlocks(IEnumerable<ShowTimeSeat> availableSeats)
    {
        var blocks = new List<SeatBlock>();
        SeatBlock? currentBlock = null;
        ShowTimeSeat? previousSeat = null;

        foreach (var seat in availableSeats)
        {
            if (currentBlock is null)
            {
                currentBlock = new SeatBlock();
                currentBlock.Seats.Add(seat);
            }
            else
            {
                bool isAdjacent = previousSeat is not null &&
                    previousSeat.Column + previousSeat.ColSpan == seat.Column;

                if (isAdjacent)
                {
                    currentBlock.Seats.Add(seat);
                }
                else
                {
                    blocks.Add(currentBlock);
                    currentBlock = new SeatBlock();
                    currentBlock.Seats.Add(seat);
                }
            }

            previousSeat = seat;
        }

        if (currentBlock is not null)
        {
            blocks.Add(currentBlock);
        }

        return blocks;
    }

    private class SeatBlock
    {
        public List<ShowTimeSeat> Seats { get; } = new();
        public int TotalSpan => Seats.Sum(s => s.ColSpan);
    }
}
