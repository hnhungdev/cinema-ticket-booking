using CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;

namespace CinemaTicketBooking.Application.Features.PricingPolicies.Commands;

public sealed record ConfigurePricingPoliciesCommand(ConfigurePricingPolicyDto Dto) : ICommand;

public class ConfigurePricingPoliciesValidator : AbstractValidator<ConfigurePricingPoliciesCommand>
{
    public ConfigurePricingPoliciesValidator()
    {
        RuleFor(x => x.Dto)
            .NotNull()
            .WithMessage("Pricing policy configuration is required.")
            .DependentRules(() =>
            {
                RuleFor(x => x.Dto.CinemaId)
                    .NotEmpty()
                    .WithMessage("Cinema ID is invalid.");

                RuleFor(x => x.Dto.BasePrice)
                    .GreaterThan(0)
                    .WithMessage("Base price must be positive.");

                RuleFor(x => x.Dto.ScreenCoefficients)
                    .NotEmpty()
                    .WithMessage("Screen coefficients are required.")
                    .Must(x => x.All(y => y.Value > 0))
                    .WithMessage("All screen coefficients must be positive.");

                RuleFor(x => x.Dto.SeatCoefficients)
                    .NotEmpty()
                    .WithMessage("Seat coefficients are required.")
                    .Must(x => x.All(y => y.Value > 0))
                    .WithMessage("All seat coefficients must be positive.");

                RuleFor(x => x.Dto.WeekendCoefficient)
                    .GreaterThan(0)
                    .WithMessage("Weekend coefficient must be positive.");
            });
    }
}
public class ConfigurePricingPoliciesCommandHandler(IUnitOfWork uow) : ICommandHandler<ConfigurePricingPoliciesCommand>
{
    public async Task Handle(ConfigurePricingPoliciesCommand command, CancellationToken ct)
    {
        var existingPolicies = await uow.PricingPolicies.GetByCinemaIdAsync(command.Dto.CinemaId, ct);

        uow.PricingPolicies.RemoveRange(existingPolicies);

        var policies = PricingPolicy.CreateForCinema(
            cinemaId: command.Dto.CinemaId,
            basePrice: command.Dto.BasePrice,
            screenCoefficients: command.Dto.ScreenCoefficients,
            seatCoefficients: command.Dto.SeatCoefficients,
            weekendCoefficient: command.Dto.WeekendCoefficient);

        uow.PricingPolicies.AddRange(policies);

        await uow.SaveChangesAsync(ct);
    }
}

