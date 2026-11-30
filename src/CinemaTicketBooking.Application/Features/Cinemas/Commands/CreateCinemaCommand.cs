using CinemaTicketBooking.Application.Common.Validators;
using CinemaTicketBooking.Application.Features.Cinemas.Dtos;

namespace CinemaTicketBooking.Application.Features.Cinemas.Commands;

public sealed record CreateCinemaCommand(CreateCinemaDto Dto) : ICommand<Guid>;

public class CreateCinemaValidator : AbstractValidator<CreateCinemaCommand>
{
    public CreateCinemaValidator()
    {
        RuleFor(x => x.Dto.Name)
            .NotEmpty()
            .WithMessage("Cinema name is required.");

        RuleFor(x => x.Dto.Address)
            .NotEmpty()
            .WithMessage("Cinema address is required.");
        
        RuleFor(x => x.Dto.ImageUrl)
            .NotEmpty()
            .WithMessage("Thumbnail URL is required.")
            .MustBeAbsoluteUrl()
            .WithMessage("Thumbnail URL must be a valid absolute URL.");
    }
}

public class CreateCinemaHandler(IUnitOfWork uow) : ICommandHandler<CreateCinemaCommand, Guid>
{
    public async Task<Guid> Handle(CreateCinemaCommand command, CancellationToken ct)
    {
        var cinema = Cinema.Create(
            command.Dto.Name,
            command.Dto.ImageUrl,
            command.Dto.Address);

        uow.Cinemas.Add(cinema);

        await uow.SaveChangesAsync(ct);

        return cinema.Id;
    }
}

