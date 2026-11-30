using CinemaTicketBooking.Application.Common.Pagination;

namespace CinemaTicketBooking.Application.Abstractions.Identity;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetPagedUsersAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? role,
        string? status,
        CancellationToken ct = default);
    Task CreateUserAsync(CreateUserDto dto, CancellationToken ct = default);
    Task UpdateUserAsync(Guid userId, UpdateUserDto dto, CancellationToken ct = default);
    Task LockUserAsync(Guid userId, CancellationToken ct = default);
    Task UnlockUserAsync(Guid userId, CancellationToken ct = default);
    Task ResetPasswordAsync(Guid userId, string newPassword, CancellationToken ct = default);
}

public sealed record UserDto(
    Guid Id,
    string Email,
    bool IsLockedOut,
    string Role,
    string FullName,
    string? PhoneNumber
);

public sealed record CreateUserDto(
    string Email,
    string Password,
    string FullName,
    Guid RoleId);

public sealed record UpdateUserDto(
    string FullName,
    Guid RoleId);

public sealed record ResetPasswordDto(
    string NewPassword);