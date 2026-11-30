using CinemaTicketBooking.Application.Features.Concessions.Dtos;
using CinemaTicketBooking.Application.Features.Concessions.Services;

namespace CinemaTicketBooking.Application.Features.Concessions.Queries;

public class GetConcessionsQuery : IQuery<IReadOnlyList<ConcessionDto>>;

public class GetConcessionsHandler(IConcessionQueryService service) : IQueryHandler<GetConcessionsQuery, IReadOnlyList<ConcessionDto>>
{ 
    public async Task<IReadOnlyList<ConcessionDto>> Handle(GetConcessionsQuery query, CancellationToken ct)
    {
        return await service.GetConcessionsAsync(ct);
    }
}
