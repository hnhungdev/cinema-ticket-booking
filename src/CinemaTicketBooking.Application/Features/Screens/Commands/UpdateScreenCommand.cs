using CinemaTicketBooking.Application.Features.Screens.Dtos;

namespace CinemaTicketBooking.Application.Features.Screens.Commands;

public sealed record UpdateScreenCommand(Guid Id, UpdateScreenDto Dto) : ICommand;

public class UpdateScreenCommandValidator : AbstractValidator<UpdateScreenCommand>
{
    public UpdateScreenCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Screen ID is required.");

        RuleFor(x => x.Dto)
            .NotNull()
            .WithMessage("Screen info is required.");

        RuleFor(x => x.Dto.Code)
            .NotEmpty()
            .WithMessage("Screen code is required.");

        RuleFor(x => x.Dto.ScreenType)
            .IsInEnum()
            .WithMessage("Screen type is invalid.");

        RuleFor(x => x.Dto.SeatMap)
            .NotEmpty()
            .WithMessage("SeatMap is required.");
    }
}

public sealed class UpdateScreenCommandHandler(IUnitOfWork uow)
    : ICommandHandler<UpdateScreenCommand>
{
    public async Task Handle(UpdateScreenCommand command, CancellationToken ct)
    {
        var screen = await uow.Screens.GetByIdWithSeatsAsync(command.Id, ct)
            ?? throw new NotFoundException($"Screen with ID '{command.Id}' not found.");

        if (await uow.Screens.ExistsByCodeAsync(screen.CinemaId, command.Dto.Code, screen.Id, ct))
            throw new ClientValidationException("Screen code already exists.");

        screen.Update(
            code: command.Dto.Code,
            type: command.Dto.ScreenType,
            seatMap: command.Dto.SeatMap);

        await uow.SaveChangesAsync(ct);
    }
}