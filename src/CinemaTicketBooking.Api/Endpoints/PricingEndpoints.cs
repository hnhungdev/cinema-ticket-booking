using CinemaTicketBooking.Application.Features.PricingPolicies.Commands;
using CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;
using CinemaTicketBooking.Application.Features.PricingPolicies.Queries;
using CinemaTicketBooking.Domain.Enums;

public class PricingEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/pricing")
            .WithTags("Pricing")
            .RequireAuthorization(PermissionNames.PricingPoliciesView);

        var adminManageGroup = app.MapGroup("api/admin/pricing")
            .WithTags("Pricing")
            .RequireAuthorization(PermissionNames.PricingPoliciesManage);

        adminReadGroup.MapGet("/", GetPagedPricingAsync);

        adminManageGroup.MapPost("/configure", ConfigurePricingAsync);
    }

    private static async Task<IResult> GetPagedPricingAsync(
        ISender sender, 
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] Guid? cinemaId,
        [FromQuery] ScreenType? screenType,
        [FromQuery] SeatType? seatType,
        CancellationToken ct)
    {
        var query = new GetPagedPricingPoliciesQuery(pageNumber, pageSize, cinemaId, screenType, seatType);
        var result = await sender.Send(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> ConfigurePricingAsync(
        ISender sender, 
        [FromBody] ConfigurePricingPolicyDto dto,
        CancellationToken ct)
    {
        var command = new ConfigurePricingPoliciesCommand(dto);
        await sender.Send(command, ct);
        return Results.Ok();
    }
}