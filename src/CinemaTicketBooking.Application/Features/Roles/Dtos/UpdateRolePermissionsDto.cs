namespace CinemaTicketBooking.Application.Features.Roles.Dtos;

public sealed record UpdateRolePermissionsDto(IReadOnlyCollection<string> PermissionNames);