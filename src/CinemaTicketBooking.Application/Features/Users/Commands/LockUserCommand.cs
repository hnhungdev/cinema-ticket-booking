using CinemaTicketBooking.Application.Abstractions.Identity;

namespace CinemaTicketBooking.Application.Features.Users.Commands;

public sealed record LockUserCommand(Guid Id) : ICommand;

public class LockUserCommandValidator : AbstractValidator<LockUserCommand>
{
    public LockUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("User ID is required.");
    }
}

public class LockUserCommandHandler(
    IUserService userService) : ICommandHandler<LockUserCommand>
{
    public async Task Handle(LockUserCommand command, CancellationToken ct)
    {
        await userService.LockUserAsync(command.Id, ct);
    }
}