using CinemaTicketBooking.Application.Features.Screens.Dtos;

namespace CinemaTicketBooking.Application.Features.Screens.Commands;

public sealed record CreateScreenCommand(CreateScreenDto Dto) : ICommand<Guid>;

public class CreateScreenCommandValidator : AbstractValidator<CreateScreenCommand>
{
    public CreateScreenCommandValidator()
    {
        RuleFor(x => x.Dto)
            .NotNull()
            .WithMessage("Screen info is required.");

        RuleFor(x => x.Dto.CinemaId)
            .NotEmpty()
            .WithMessage("Cinema ID is required.");

        RuleFor(x => x.Dto.Code)
            .NotEmpty()
            .WithMessage("Screen code is required.");

        RuleFor(x => x.Dto.SeatMap)
            .NotEmpty()
            .WithMessage("SeatMap is required.");

        RuleFor(x => x.Dto.ScreenType)
            .IsInEnum()
            .WithMessage("Screen type is invalid.");
    }
}

public sealed class CreateScreenCommandHandler(IUnitOfWork uow)
    : ICommandHandler<CreateScreenCommand, Guid>
{
    public async Task<Guid> Handle(CreateScreenCommand command, CancellationToken ct)
    {
        if (await uow.Screens.ExistsByCodeAsync(command.Dto.CinemaId, command.Dto.Code, null, ct))
            throw new ClientValidationException("Screen code already exists.");
            
        var screen = Screen.Create(
            cinemaId: command.Dto.CinemaId,
            code: command.Dto.Code,
            seatMap: command.Dto.SeatMap,
            type: command.Dto.ScreenType);

        uow.Screens.Add(screen);

        await uow.SaveChangesAsync(ct);

        return screen.Id;
    }
}