using CinemaTicketBooking.Application.Common.Validators;
using CinemaTicketBooking.Application.Features.Movies.Dtos;

namespace CinemaTicketBooking.Application.Features.Movies.Commands;

public sealed record UpdateMovieCommand(Guid Id, UpdateMovieDto Dto) : ICommand;

public class UpdateMovieValidator : AbstractValidator<UpdateMovieCommand>
{
    public UpdateMovieValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Movie ID is required.");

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
    }
}

public class UpdateMovieCommandHandler(IUnitOfWork uow) : ICommandHandler<UpdateMovieCommand>
{
    public async Task Handle(UpdateMovieCommand command, CancellationToken ct)
    {
        var movie = await uow.Movies.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Movie with ID '{command.Id}' not found.");

        movie.Update(
            command.Dto.Name,
            command.Dto.Description,
            command.Dto.ImageUrl,
            command.Dto.Studio,
            command.Dto.Director,
            command.Dto.OfficialTrailerUrl,
            command.Dto.Duration,
            command.Dto.Genre);

        await uow.SaveChangesAsync(ct);
    }
}

