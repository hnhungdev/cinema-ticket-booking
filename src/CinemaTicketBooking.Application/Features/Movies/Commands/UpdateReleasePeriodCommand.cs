using CinemaTicketBooking.Application.Features.Movies.Dtos;

namespace CinemaTicketBooking.Application.Features.Movies.Commands;

public sealed record UpdateReleasePeriodCommand(Guid Id, UpdateReleasePeriodDto Dto) : ICommand;

public class UpdateReleasePeriodValidator : AbstractValidator<UpdateReleasePeriodCommand>
{
    public UpdateReleasePeriodValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Movie ID is required.");

        RuleFor(x => x.Dto.EndDate)
            .GreaterThan(x => x.Dto.ReleaseDate)
            .When(x => x.Dto.EndDate.HasValue)
            .WithMessage("Movie end date cannot be in the past or before release date.");
    }
}

public class UpdateReleasePeriodCommandHandler(IUnitOfWork uow) : ICommandHandler<UpdateReleasePeriodCommand>
{
    public async Task Handle(UpdateReleasePeriodCommand command, CancellationToken ct)
    {
        var movie = await uow.Movies.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Movie with ID '{command.Id}' not found.");

        movie.UpdateReleasePeriod(
            command.Dto.ReleaseDate,
            command.Dto.EndDate);

        await uow.SaveChangesAsync(ct);
    }
}