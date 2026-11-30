using CinemaTicketBooking.Application.Common.Validators;
using CinemaTicketBooking.Application.Features.Concessions.Dtos;

namespace CinemaTicketBooking.Application.Features.Concessions.Commands;

public sealed record UpdateConcessionCommand(Guid Id, UpdateConcessionDto Dto) : ICommand;

public class UpdateConcessionValidator : AbstractValidator<UpdateConcessionCommand>
{
    public UpdateConcessionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Concession ID is required.");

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

public class UpdateConcessionCommandHandler(IUnitOfWork uow) : ICommandHandler<UpdateConcessionCommand>
{
    public async Task Handle(UpdateConcessionCommand command, CancellationToken ct)
    {
        var concession = await uow.Concessions.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Concession with ID {command.Id} not found.");

        concession.Update(
            command.Dto.Name,
            command.Dto.Price,
            command.Dto.ImageUrl
        );

        await uow.SaveChangesAsync(ct);
    }
}