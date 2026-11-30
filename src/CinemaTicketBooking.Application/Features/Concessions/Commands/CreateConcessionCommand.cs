using CinemaTicketBooking.Application.Common.Validators;
using CinemaTicketBooking.Application.Features.Concessions.Dtos;

namespace CinemaTicketBooking.Application.Features.Concessions.Commands;

public sealed record CreateConcessionCommand(CreateConcessionDto Dto) : ICommand<Guid>;

public class CreateConcessionValidator : AbstractValidator<CreateConcessionCommand>
{
    public CreateConcessionValidator()
    {
        RuleFor(x => x.Dto.Name)
            .NotEmpty()
            .WithMessage("Concession name is required.");

        RuleFor(x => x.Dto.Price)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Price cannot be negative.");

        RuleFor(x => x.Dto.ImageUrl)
            .NotEmpty()
            .WithMessage("Image URL is required.")
            .MustBeAbsoluteUrl()
            .WithMessage("Image URL must be a valid absolute URL.");
    }
}

public class CreateConcessionCommandHandler(IUnitOfWork uow) : ICommandHandler<CreateConcessionCommand, Guid>
{
    public async Task<Guid> Handle(CreateConcessionCommand command, CancellationToken ct)
    {
        var concession = Concession.Create(
            command.Dto.Name,
            command.Dto.Price,
            command.Dto.ImageUrl);

        uow.Concessions.Add(concession);

        await uow.SaveChangesAsync(ct);

        return concession.Id;
    }
}