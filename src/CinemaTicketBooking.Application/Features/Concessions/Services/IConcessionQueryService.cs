using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Concessions.Dtos;

namespace CinemaTicketBooking.Application.Features.Concessions.Services;

public interface IConcessionQueryService
{
    Task<IReadOnlyList<ConcessionDto>> GetConcessionsAsync(CancellationToken ct = default);
    
    Task<PagedResult<ConcessionDto>> GetPagedConcessionsAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        CancellationToken ct = default);
}