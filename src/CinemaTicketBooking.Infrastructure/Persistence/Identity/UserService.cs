using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly AppDbContext _dbContext;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        AppDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    public async Task<PagedResult<UserDto>> GetPagedUsersAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? role,
        string? status,
        CancellationToken ct = default)
    {
        var query = _userManager.Users
            .AsNoTracking();

        var roleFilter = role?.Trim();
        if (!string.IsNullOrEmpty(roleFilter))
        {
            var userIdsInRole = _dbContext.UserRoles
                .Join(
                    _dbContext.Roles,
                    userRole => userRole.RoleId,
                    applicationRole => applicationRole.Id,
                    (userRole, applicationRole) => new
                    {
                        userRole.UserId,
                        applicationRole.Name
                    })
                .Where(userRole => userRole.Name == roleFilter)
                .Select(userRole => userRole.UserId);

            query = query.Where(user => userIdsInRole.Contains(user.Id));
        }

        var statusFilter = status?.Trim();
        var now = DateTimeOffset.UtcNow;
        if (string.Equals(statusFilter, "locked", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(user =>
                user.LockoutEnd.HasValue &&
                user.LockoutEnd.Value > now);
        }
        else if (string.Equals(statusFilter, "active", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(user =>
                !user.LockoutEnd.HasValue ||
                user.LockoutEnd.Value <= now);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim();

            query = query.Where(u =>
                u.Email!.Contains(searchTerm) ||
                u.FullName.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync(ct);

        var users = await query
            .OrderBy(u => u.Email)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var userIds = users.Select(user => user.Id).ToList();
        var userRoles = await (
            from userRole in _dbContext.UserRoles.AsNoTracking()
            join applicationRole in _dbContext.Roles.AsNoTracking()
                on userRole.RoleId equals applicationRole.Id
            where userIds.Contains(userRole.UserId)
            orderby applicationRole.Name
            select new { userRole.UserId, RoleName = applicationRole.Name })
            .ToListAsync(ct);

        var rolesByUserId = userRoles
            .GroupBy(userRole => userRole.UserId)
            .ToDictionary(
                userRolesForUser => userRolesForUser.Key,
                userRolesForUser => userRolesForUser.First().RoleName ?? string.Empty);

        var userDtos = new List<UserDto>(users.Count);

        foreach (var user in users)
        {
            rolesByUserId.TryGetValue(user.Id, out var userRole);

            userDtos.Add(new UserDto(
                user.Id,
                user.Email!,
                IsLockedOut(user),
                userRole ?? string.Empty,
                user.FullName,
                user.PhoneNumber));
        }

        return PagedResult<UserDto>.Create(
            items: userDtos,
            pageNumber: pageNumber,
            pageSize: pageSize,
            totalItems: totalCount);
    }

    public async Task CreateUserAsync(
        CreateUserDto dto,
        CancellationToken ct = default)
    {
        var role = await _roleManager.FindByIdAsync(dto.RoleId.ToString());

        if (role is null)
            throw new NotFoundException("Role not found.");

        var existingUser = await _userManager.FindByEmailAsync(dto.Email);

        if (existingUser is not null)
            throw new ClientValidationException("Email is already registered.");

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(
            user,
            dto.Password);

        EnsureSuccess(createResult);

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            role.Name!);

        if (!roleResult.Succeeded)
        {
            // Rollback user nếu gán role thất bại.
            await _userManager.DeleteAsync(user);

            EnsureSuccess(roleResult);
        }
    }

    public async Task UpdateUserAsync(
        Guid userId,
        UpdateUserDto dto,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            throw new NotFoundException("User not found.");

        var role = await _roleManager.FindByIdAsync(dto.RoleId.ToString());

        if (role is null)
            throw new NotFoundException("Role not found.");

        user.FullName = dto.FullName;

        var updateResult = await _userManager.UpdateAsync(user);

        EnsureSuccess(updateResult);

        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Count > 0)
        {
            var removeRolesResult =
                await _userManager.RemoveFromRolesAsync(user, currentRoles);

            EnsureSuccess(removeRolesResult);
        }

        var addRoleResult =
            await _userManager.AddToRoleAsync(user, role.Name!);

        EnsureSuccess(addRoleResult);
    }

    public async Task LockUserAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            throw new NotFoundException("User not found.");

        if (!user.LockoutEnabled)
        {
            var enableLockoutResult =
                await _userManager.SetLockoutEnabledAsync(user, true);

            EnsureSuccess(enableLockoutResult);
        }

        // Khóa vô thời hạn.
        var lockResult =
            await _userManager.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.MaxValue);

        EnsureSuccess(lockResult);
    }

    public async Task UnlockUserAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            throw new NotFoundException("User not found.");

        var result =
            await _userManager.SetLockoutEndDateAsync(user, null);

        EnsureSuccess(result);
    }

    public async Task ResetPasswordAsync(
        Guid userId,
        string newPassword,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            throw new NotFoundException("User not found.");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(
            user,
            token,
            newPassword);

        EnsureSuccess(result);
    }

    private static bool IsLockedOut(ApplicationUser user)
    {
        return user.LockoutEnd.HasValue &&
               user.LockoutEnd.Value > DateTimeOffset.UtcNow;
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join(
            "; ",
            result.Errors.Select(e => e.Description));

        throw new InvalidOperationException(errors);
    }
}