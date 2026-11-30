using CinemaTicketBooking.Application.Abstractions.Otp;
using CinemaTicketBooking.Application.Features.Identity.Dtos;
using CinemaTicketBooking.Application.Features.Identity.EventHandlers;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public sealed record ResetPasswordCommand(ResetPasswordRequest Request) : ICommand;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Request.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Email is invalid.");
    }
}

public sealed class ResetPasswordCommandHandler(
    IPublisher publisher,
    IOtpService otpService) : ICommandHandler<ResetPasswordCommand>
{
    public async Task Handle(ResetPasswordCommand command, CancellationToken ct)
    {
        var otp = await otpService.GenerateAndStoreOtpAsync(
            command.Request.Email,
            OtpTypeEnum.ResetPassword, null);

        await publisher.Publish(
            new OtpGeneratedEvent(
                command.Request.Email,
                otp,
                OtpTypeEnum.ResetPassword),
             ct);
    }
}