using CinemaTicketBooking.Application.Abstractions.Identity;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public sealed record RefreshAccessTokenCommand(string RefreshToken) : ICommand<LoginResponse>;

public sealed class RefreshAccessTokenCommandValidator : AbstractValidator<RefreshAccessTokenCommand>
{
    public RefreshAccessTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .WithMessage("Refresh token is required.");
    }
}

public sealed class RefreshAccessTokenCommandHandler(
    IIdentityService identityService)
    : ICommandHandler<RefreshAccessTokenCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(
        RefreshAccessTokenCommand command,
        CancellationToken ct)
    {
        var result = await identityService.RefreshAsync(command.RefreshToken, ct);

        return result;
    }
}
