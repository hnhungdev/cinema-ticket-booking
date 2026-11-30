using CinemaTicketBooking.Application.Abstractions.Identity;

namespace CinemaTicketBooking.Application.Features.Users.Commands;

public sealed record UpdateUserCommand(Guid Id, UpdateUserDto User) : ICommand;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.User.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.");

        RuleFor(x => x.User.RoleId)
            .NotEmpty()
            .WithMessage("Role is required.");
    }
}

public class UpdateUserCommandHandler(
    IUserService userService) : ICommandHandler<UpdateUserCommand>
{
    public async Task Handle(UpdateUserCommand command, CancellationToken ct)
    {
        await userService.UpdateUserAsync(command.Id, command.User, ct);
    }
}