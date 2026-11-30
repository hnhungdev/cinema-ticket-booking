using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Abstractions.Otp;
using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Features.Identity.Dtos;
using CinemaTicketBooking.Application.Features.Identity.EventHandlers;

namespace CinemaTicketBooking.Application.Features.Identity.Commands;

public sealed record RegisterCommand(RegisterInfo RegisterInfo) : ICommand;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.RegisterInfo.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.");

        RuleFor(x => x.RegisterInfo.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Email is invalid.");
    }
}

public sealed class RegisterCommandHandler(
    IPublisher publisher,
    IOtpService otpService,
    IIdentityService identityService) : ICommandHandler<RegisterCommand>
{

    public async Task Handle(RegisterCommand command, CancellationToken ct)
    {
        if (await identityService.ExistsByEmailAsync(command.RegisterInfo.Email, ct))
            throw new ClientValidationException("Email is already registered.");

        var otp = await otpService.GenerateAndStoreOtpAsync(
            command.RegisterInfo.Email,
            OtpTypeEnum.Register,
            command.RegisterInfo);

        await publisher.Publish(
            new OtpGeneratedEvent(
                command.RegisterInfo.Email,
                otp,
                OtpTypeEnum.Register), ct);
    }
}