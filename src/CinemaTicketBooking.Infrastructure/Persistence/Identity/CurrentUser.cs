using System.Security.Claims;
using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Common.Constants;
using CinemaTicketBooking.Application.Common.Exceptions;
using Microsoft.AspNetCore.Http;

public sealed class CurrentUser(IHttpContextAccessor accessor)
    : ICurrentUser
{
    private ClaimsPrincipal? User
        => accessor.HttpContext?.User;

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated ?? false;

    public Guid UserId =>
        Guid.TryParse(
            User?.FindFirstValue(
                ClaimTypes.NameIdentifier),
            out var id)
                ? id
                : throw new UnauthorizedException("User is not authenticated.");

    public string Email =>
        User?.FindFirstValue(ClaimTypes.Email) 
            ?? throw new UnauthorizedException("User is not authenticated.");

     public IReadOnlyList<string> Roles =>
        User?
            .FindAll(ClaimTypes.Role)
            .Select(x => x.Value)
            .ToArray()
        ?? [];

    public IReadOnlySet<string> Permissions =>
        User?
            .FindAll(CustomClaimTypes.Permission)
            .Select(x => x.Value)
            .ToHashSet()
        ?? [];
}
