namespace CinemaTicketBooking.Application.Common.Pagination;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; }

    public int PageNumber { get; }

    public int PageSize { get; }

    public int TotalItems { get; }

    public int TotalPages { get; }

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

    private PagedResult(
        IReadOnlyList<T> items,
        int pageNumber,
        int pageSize,
        int totalItems)
    {
        Items = items;
        PageNumber = pageNumber;
        PageSize = pageSize;
        TotalItems = totalItems;
        TotalPages = pageSize == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)pageSize);
    }

    public static PagedResult<T> Create(
        IEnumerable<T> items,
        int pageNumber,
        int pageSize,
        int totalItems)
    {
        if (pageNumber <= 0)
            throw new ArgumentException("PageNumber must be >= 1");

        if (pageSize <= 0)
            throw new ArgumentException("PageSize must be >= 1");

        var list = items as IReadOnlyList<T> ?? items.ToList();

        return new PagedResult<T>(
            list,
            pageNumber,
            pageSize,
            totalItems);
    }
}