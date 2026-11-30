using CinemaTicketBooking.Application.Features.Screens.Dtos;
using CinemaTicketBooking.Application.Features.Screens.Services;

namespace CinemaTicketBooking.Application.Features.Screens.Queries;

public sealed record GetScreenByIdQuery(Guid Id) : IQuery<ScreenDetailDto>;

public class GetScreenByIdValidator : AbstractValidator<GetScreenByIdQuery>
{
    public GetScreenByIdValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Screen ID is required.");
    }
}

public class GetScreenByIdHandler(IScreenQueryService service) : IQueryHandler<GetScreenByIdQuery, ScreenDetailDto>
{
    public async Task<ScreenDetailDto> Handle(GetScreenByIdQuery query, CancellationToken ct)
    {
        return await service.GetByIdWithSeatsAsync(query.Id, ct)
            ?? throw new NotFoundException($"Screen with ID '{query.Id}' not found.");
    }
}