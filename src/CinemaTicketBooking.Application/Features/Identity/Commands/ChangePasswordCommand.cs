using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Identity.Dtos;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public sealed record ChangePasswordCommand(
    Guid UserId,
    ChangePasswordRequest Request)
    : ICommand;

public sealed class ChangePasswordCommandValidator
    : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.Request.CurrentPassword)
            .NotEmpty()
            .WithMessage("Current password is required.");

        RuleFor(x => x.Request.NewPassword)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MinimumLength(6)
            .WithMessage("Password must be at least 6 characters.")
            .Matches("[A-Z]")
            .WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]")
            .WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]")
            .WithMessage("Password must contain at least one digit.")
            .Matches("[^a-zA-Z0-9]")
            .WithMessage("Password must contain at least one non-alphanumeric character.");
    }
}

public sealed class ChangePasswordCommandHandler(
    IIdentityService identityService,
    IUnitOfWork uow)
    : ICommandHandler<ChangePasswordCommand>
{
    public async Task Handle(ChangePasswordCommand command, CancellationToken ct)
    {
        await identityService.ChangePasswordAsync(
            command.UserId,
            command.Request.CurrentPassword,
            command.Request.NewPassword,
            ct);

        await uow.SaveChangesAsync(ct);
    }
}
