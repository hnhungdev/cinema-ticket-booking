using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Roles.Dtos;

namespace CinemaTicketBooking.Application.Features.Roles.Commands;

public sealed record UpdateRolePermissionsCommand(Guid RoleId, UpdateRolePermissionsDto Dto) : ICommand;

public class UpdateRolePermissionsValidator : AbstractValidator<UpdateRolePermissionsCommand>
{
    public UpdateRolePermissionsValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty()
            .WithMessage("Role ID is required.");

        RuleFor(x => x.Dto)
            .NotNull()
            .WithMessage("Role permissions are required.");
    }
}

public class UpdateRolePermissionsCommandHandler(
   IRoleService roleService) : ICommandHandler<UpdateRolePermissionsCommand>
{
    public async Task Handle(UpdateRolePermissionsCommand command, CancellationToken ct)
    {
        await roleService.UpdateRolePermissionsAsync(command.RoleId, command.Dto.PermissionNames, ct);
    }
}