using System.Security.Claims;
using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Common.Constants;
using CinemaTicketBooking.Application.Common.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public sealed class RoleService : IRoleService
{
    private readonly RoleManager<ApplicationRole> _roleManager;

    public RoleService(RoleManager<ApplicationRole> roleManager)
    {
        _roleManager = roleManager;
    }

    public async Task<IReadOnlyList<RoleDropdownDto>> GetAllRolesAsync(
        CancellationToken ct = default)
    {
        return await _roleManager.Roles
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new RoleDropdownDto(x.Id, x.Name!))
            .ToListAsync(ct);
    }

    public async Task<RoleManagementDto> GetRoleManagementAsync(
        CancellationToken ct = default)
    {
        var roles = _roleManager.Roles
            .OrderBy(x => x.Name)
            .ToList();

        var roleDtos = new List<RoleDto>(roles.Count);

        var permissions = PermissionSeeder.All
            .Select(x => new PermissionDto(
                Name: x.Key,
                DisplayName: x.Value))
            .ToList();

        var rolePermissions =
            new Dictionary<Guid, HashSet<string>>();

        foreach (var role in roles)
        {
            var claims = await _roleManager.GetClaimsAsync(role);

            var permissionNames = claims
                .Where(x => x.Type == PermissionNames.ClaimType)
                .Select(x => x.Value)
                .ToHashSet();

            rolePermissions[role.Id] = permissionNames;

            roleDtos.Add(
                new RoleDto(
                    Id: role.Id,
                    Name: role.Name!,
                    DisplayName: role.DisplayName,
                    PermissionCount: permissionNames.Count));
        }

        return new RoleManagementDto(
            Roles: roleDtos,
            Permissions: permissions,
            RolePermissions: rolePermissions);
    }

    public async Task UpdateRolePermissionsAsync(
        Guid roleId,
        IReadOnlyCollection<string> permissionNames,
        CancellationToken ct = default)
    {
        var role = await _roleManager.FindByIdAsync(
            roleId.ToString());

        if (role is null)
        {
            throw new NotFoundException($"Role '{roleId}' was not found.");
        }

        var allowedPermissions =
            PermissionSeeder.All.Keys.ToHashSet();

        var requestedPermissions =
            permissionNames
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet();

        var invalidPermissions =
            requestedPermissions
                .Except(allowedPermissions)
                .ToList();

        if (invalidPermissions.Count > 0)
        {
            throw new InvalidOperationException(
                $"Invalid permissions: {string.Join(", ", invalidPermissions)}");
        }

        var existingClaims =
            await _roleManager.GetClaimsAsync(role);

        var existingPermissionClaims =
            existingClaims
                .Where(x => x.Type == PermissionNames.ClaimType)
                .ToList();

        var existingPermissions =
            existingPermissionClaims
                .Select(x => x.Value)
                .ToHashSet();

        // Add new permissions
        foreach (var permission in requestedPermissions.Except(existingPermissions))
        {
            var result = await _roleManager.AddClaimAsync(
                role,
                new Claim(
                    PermissionNames.ClaimType,
                    permission));

            EnsureSuccess(result);
        }

        // Remove permissions that are no longer assigned
        foreach (var claim in existingPermissionClaims)
        {
            if (requestedPermissions.Contains(claim.Value))
                continue;

            var result = await _roleManager.RemoveClaimAsync(
                role,
                claim);

            EnsureSuccess(result);
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join(
            "; ",
            result.Errors.Select(x => x.Description));

        throw new InvalidOperationException(
            $"Role operation failed: {errors}");
    }
}