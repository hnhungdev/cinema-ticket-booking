using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using CinemaTicketBooking.Application.Features.ShowTimes.Services;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Queries;

public sealed record GetShowTimeByIdQuery(Guid Id) : IQuery<ShowTimeDetailDto>;

public class GetShowTimeByIdQueryHandler(IShowTimeQueryService service) : IQueryHandler<GetShowTimeByIdQuery, ShowTimeDetailDto>
{
    public async Task<ShowTimeDetailDto> Handle(GetShowTimeByIdQuery query, CancellationToken ct)
    {
        return await service.GetShowTimeDetailAsync(query.Id, ct)
            ?? throw new NotFoundException($"Showtime with ID '{query.Id}' not found.");
    }
}