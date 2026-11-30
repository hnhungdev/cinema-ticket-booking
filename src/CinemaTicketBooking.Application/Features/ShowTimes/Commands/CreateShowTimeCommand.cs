using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Commands;

public sealed record CreateShowTimeCommand(CreateShowTimeDto Dto) : ICommand<Guid>;

public class CreateShowTimeCommandValidator : AbstractValidator<CreateShowTimeCommand>
{
    public CreateShowTimeCommandValidator()
    {
        RuleFor(x => x.Dto.MovieId)
            .NotEmpty()
            .WithMessage("Movie ID is required.");

        RuleFor(x => x.Dto.ScreenId)
            .NotEmpty()
            .WithMessage("Screen ID is required.");

        RuleFor(x => x.Dto.StartAt)
            .GreaterThanOrEqualTo(DateTimeOffset.UtcNow)
            .WithMessage("Showtime must start in the future.");
    }
}

public class CreateShowTimeCommandHandler(IUnitOfWork uow)
    : ICommandHandler<CreateShowTimeCommand, Guid>
{
    public async Task<Guid> Handle(CreateShowTimeCommand command, CancellationToken ct)
    {
        var movie = await uow.Movies.GetByIdAsync(command.Dto.MovieId, ct)
            ?? throw new NotFoundException($"Movie with ID '{command.Dto.MovieId}' not found.");

        var showDate = DateOnly.FromDateTime(command.Dto.StartAt.DateTime);

        if (movie.GetStatus(showDate) == MovieStatus.NoShow)
        {
            throw new ClientValidationException("Movie is not available for showing on this date.");
        }

        var screen = await uow.Screens.GetByIdWithSeatsAsync(command.Dto.ScreenId, ct)
            ?? throw new NotFoundException($"Screen with ID '{command.Dto.ScreenId}' not found.");

        if (!screen.IsActive)
        {
            throw new ClientValidationException($"Screen '{screen.Code}' is inactive.");
        }

        var pricingPolicies =
            await uow.PricingPolicies.GetByCinemaIdAndScreenTypeAsync(
                screen.CinemaId,
                screen.Type,
                ct);

        if (pricingPolicies.Count == 0)
        {
            throw new ClientValidationException($"Screen '{screen.Code}' has no pricing policy.");
        }

        var showTime = ShowTime.Create(
            movie,
            screen,
            command.Dto.StartAt,
            pricingPolicies);

        var hasConflict = await uow.ShowTimes.ExistsConflictAsync(
            screen.Id,
            showTime.StartAt,
            showTime.EndAt,
            ct);

        if (hasConflict)
        {
            throw new ClientValidationException("Screen already has another showtime during this period.");
        }

        uow.ShowTimes.Add(showTime);

        await uow.SaveChangesAsync(ct);

        return showTime.Id;
    }
}