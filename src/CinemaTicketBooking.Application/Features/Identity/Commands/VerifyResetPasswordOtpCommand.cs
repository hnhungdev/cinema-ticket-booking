using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Abstractions.Otp;
using CinemaTicketBooking.Application.Features.Identity.Dtos;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public record VerifyResetPasswordOtpCommand(VerifyResetPasswordOtpRequest Request) : ICommand;

public sealed class VerifyResetPasswordOtpCommandValidator : AbstractValidator<VerifyResetPasswordOtpCommand>
{
    public VerifyResetPasswordOtpCommandValidator()
    {
        RuleFor(x => x.Request.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Email is invalid.");

        RuleFor(x => x.Request.Otp)
            .NotEmpty()
            .Length(6)
            .Matches(@"^\d+$");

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

public sealed class VerifyResetPasswordOtpCommandHandler(
    IOtpService otpService,
    IIdentityService identityService)
    : ICommandHandler<VerifyResetPasswordOtpCommand>
{
    public async Task Handle(
        VerifyResetPasswordOtpCommand command,
        CancellationToken ct)
    {
        var result = await otpService
            .VerifyOtpAsync<object?>(
                command.Request.Email,
                command.Request.Otp,
                OtpTypeEnum.ResetPassword);

        if (!result.Success)
            throw new ClientValidationException(result.Message);

        await identityService.ResetPasswordAsync(
           command.Request.Email,
           command.Request.NewPassword,
           ct);
    }
}