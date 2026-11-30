using CinemaTicketBooking.Application.Abstractions.Identity;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public sealed record LoginCommand(LoginRequest Request) : ICommand<LoginResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Request.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Email is invalid.");

        RuleFor(x => x.Request.Password)
            .NotEmpty()
            .WithMessage("Password is required.");
    }
}

public sealed class LoginCommandHandler(IIdentityService identityService)
    : ICommandHandler<LoginCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(LoginCommand command, CancellationToken ct)
    {
        return await identityService.LoginAsync(command.Request, ct);
    }
}