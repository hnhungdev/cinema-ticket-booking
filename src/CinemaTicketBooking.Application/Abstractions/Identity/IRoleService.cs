namespace CinemaTicketBooking.Application.Abstractions.Identity;

public interface IRoleService
{
    Task<IReadOnlyList<RoleDropdownDto>> GetAllRolesAsync(
        CancellationToken ct = default);

    Task<RoleManagementDto> GetRoleManagementAsync(
        CancellationToken ct = default);

    Task UpdateRolePermissionsAsync(
        Guid roleId,
        IReadOnlyCollection<string> permissionNames,
        CancellationToken ct = default);
}

public sealed record RoleDropdownDto(
    Guid Id,
    string Name
);

public sealed record RoleManagementDto(
    IReadOnlyList<RoleDto> Roles,
    IReadOnlyList<PermissionDto> Permissions,
    Dictionary<Guid, HashSet<string>> RolePermissions
);

public sealed record RoleDto(
    Guid Id,
    string Name,
    string DisplayName,
    int PermissionCount
);

public sealed record PermissionDto(
    string Name,
    string DisplayName
);