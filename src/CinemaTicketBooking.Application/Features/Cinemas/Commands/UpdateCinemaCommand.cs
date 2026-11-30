using CinemaTicketBooking.Application.Common.Validators;
using CinemaTicketBooking.Application.Features.Cinemas.Dtos;

namespace CinemaTicketBooking.Application.Features.Cinemas.Commands;

public sealed record UpdateCinemaCommand(Guid Id, UpdateCinemaDto Dto) : ICommand;

public class UpdateCinemaValidator : AbstractValidator<UpdateCinemaCommand>
{
    public UpdateCinemaValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Cinema ID is required.");

        RuleFor(x => x.Dto.Name)
            .NotEmpty()
            .WithMessage("Cinema name is required.");

        RuleFor(x => x.Dto.ImageUrl)
            .NotEmpty()
            .WithMessage("Thumbnail URL is required.")
            .MustBeAbsoluteUrl()
            .WithMessage("Thumbnail URL must be a valid absolute URL.");
    }
}
public class UpdateCinemaCommandHandler(IUnitOfWork uow) : ICommandHandler<UpdateCinemaCommand>
{
    public async Task Handle(UpdateCinemaCommand command, CancellationToken ct)
    {
        var cinema = await uow.Cinemas.GetByIdAsync(command.Id, ct)
            ?? throw new NotFoundException($"Cinema with ID '{command.Id}' not found.");

        cinema.Update(
            command.Dto.Name,
            command.Dto.ImageUrl,
            command.Dto.Address);

        await uow.SaveChangesAsync(ct);
    }
}