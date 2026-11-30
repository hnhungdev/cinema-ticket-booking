using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Abstractions.Otp;
using CinemaTicketBooking.Application.Features.Identity.Dtos;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public record VerifyRegisterOtpCommand(VerifyRegisterOtpRequest Request) : ICommand;

public sealed class VerifyRegisterOtpCommandValidator : AbstractValidator<VerifyRegisterOtpCommand>
{
    public VerifyRegisterOtpCommandValidator()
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

        RuleFor(x => x.Request.Password)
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

public sealed class VerifyRegisterOtpCommandHandler(
    IOtpService otpService,
    IIdentityService identityService) : ICommandHandler<VerifyRegisterOtpCommand>
{
    public async Task Handle(
        VerifyRegisterOtpCommand command,
        CancellationToken ct)
    {
        var result = await otpService
            .VerifyOtpAsync<RegisterInfo>(
                command.Request.Email,
                command.Request.Otp,
                OtpTypeEnum.Register);

        if (!result.Success)
            throw new ClientValidationException(result.Message);

        var userData = result.UserData;

        if (userData is null)
            throw new ClientValidationException("Invalid OTP data.");

        await identityService.RegisterAsync(
            new RegisterRequest
            {
                FullName = userData.FullName,
                Email = userData.Email,
                Password = command.Request.Password
            }, ct);
    }
}