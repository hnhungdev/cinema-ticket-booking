using CinemaTicketBooking.Application.Common.Validators;
using CinemaTicketBooking.Application.Features.Movies.Dtos;

namespace CinemaTicketBooking.Application.Features.Movies.Commands;

public sealed record CreateMovieCommand(CreateMovieDto Dto) : ICommand<Guid>;

public class CreateMovieValidator : AbstractValidator<CreateMovieCommand>
{
    public CreateMovieValidator()
    {
        RuleFor(x => x.Dto.Name)
            .NotEmpty()
            .WithMessage("Movie name is required.");

        RuleFor(x => x.Dto.Description)
            .NotEmpty()
            .WithMessage("Movie description is required.");

        RuleFor(x => x.Dto.ImageUrl)
            .NotEmpty()
            .MustBeAbsoluteUrl()
            .WithMessage("Thumbnail URL must be a valid absolute URL.");

        RuleFor(x => x.Dto.Studio)
            .NotEmpty()
            .WithMessage("Studio is required.");

        RuleFor(x => x.Dto.Director)
            .NotEmpty()
            .WithMessage("Director is required.");

        RuleFor(x => x.Dto.OfficialTrailerUrl)
            .MustBeAbsoluteUrl()
            .WithMessage("Official trailer URL must be a valid absolute URL.");

        RuleFor(x => x.Dto.Duration)
            .InclusiveBetween(1, 600)
            .WithMessage("Duration must be between 1 and 600 minutes.");

        RuleFor(x => x.Dto.Genre)
            .IsInEnum()
            .WithMessage("Invalid movie genre.");

        RuleFor(x => x.Dto.ReleaseDate)
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Movie release date cannot be in the past.");

        RuleFor(x => x.Dto.EndDate)
            .GreaterThan(x => x.Dto.ReleaseDate)
            .When(x => x.Dto.EndDate.HasValue)
            .WithMessage("Movie end date cannot be in the past or before release date.");
    }
}

public class CreateMovieCommandHandler(IUnitOfWork uow) : ICommandHandler<CreateMovieCommand, Guid>
{
    public async Task<Guid> Handle(CreateMovieCommand command, CancellationToken ct)
    {
        var movie = Movie.Create(
            command.Dto.Name,
            command.Dto.Description,
            command.Dto.ImageUrl,
            command.Dto.Studio,
            command.Dto.Director,
            command.Dto.OfficialTrailerUrl,
            command.Dto.Duration,
            command.Dto.Genre,
            command.Dto.ReleaseDate,
            command.Dto.EndDate);

        uow.Movies.Add(movie);

        await uow.SaveChangesAsync(ct);

        return movie.Id;
    }
}

