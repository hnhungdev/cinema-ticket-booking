namespace CinemaTicketBooking.Application.Features.Movies.Commands;

public sealed record DeleteMovieCommand(Guid Id) : ICommand;

public class DeleteMovieValidator : AbstractValidator<DeleteMovieCommand>
{
    public DeleteMovieValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Movie ID is required.");
    }
}

public class DeleteMovieCommandHandler(IUnitOfWork uow) : ICommandHandler<DeleteMovieCommand>
{

    public async Task Handle(DeleteMovieCommand command, CancellationToken ct)
    {
        var movie = await uow.Movies.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Movie with ID '{command.Id}' not found.");

        var hasActiveShowTimes = await uow.ShowTimes.ExistsByMovieIdAsync(command.Id);

        if (hasActiveShowTimes)
            throw new ClientValidationException(
                "Cannot delete a movie that has upcoming or showing showtimes.");

        uow.Movies.Remove(movie);

        await uow.SaveChangesAsync(ct);
    }
}