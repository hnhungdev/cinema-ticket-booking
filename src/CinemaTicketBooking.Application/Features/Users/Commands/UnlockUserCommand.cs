using CinemaTicketBooking.Application.Abstractions.Identity;

namespace CinemaTicketBooking.Application.Features.Users.Commands;

public sealed record UnlockUserCommand(Guid Id) : ICommand;

public class UnlockUserCommandValidator : AbstractValidator<UnlockUserCommand>
{
    public UnlockUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("User ID is required.");
    }
}

public class UnlockUserCommandHandler(
    IUserService userService) : ICommandHandler<UnlockUserCommand>
{
    public async Task Handle(UnlockUserCommand command, CancellationToken ct)
    {
        await userService.UnlockUserAsync(command.Id, ct);
    }
}