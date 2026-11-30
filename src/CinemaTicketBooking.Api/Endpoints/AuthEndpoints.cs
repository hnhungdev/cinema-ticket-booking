using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Identity.Commands;
using CinemaTicketBooking.Application.Features.Identity.Dtos;

namespace CinemaTicketBooking.Api.Endpoints;

public class AuthEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/auth")
            .WithTags("Auth")
            .RequireRateLimiting("sliding");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous();

        group.MapPost("/register", RegisterAsync)
            .AllowAnonymous();

        group.MapPost("/verify-register-otp", VerifyRegisterOtpAsync)
            .AllowAnonymous();

        group.MapPost("/reset-password", ResetPasswordAsync)
            .AllowAnonymous();

        group.MapPost("/verify-reset-password-otp", VerifyResetPasswordOtpAsync)
            .AllowAnonymous();

        group.MapPost("/refresh-access-token", RefreshAccessTokenAsync)
            .AllowAnonymous();

        group.MapPost("/logout", LogoutAsync)
            .RequireAuthorization();

        group.MapPost("/change-password", ChangePasswordAsync)
            .RequireAuthorization();
    }

    private static async Task<IResult> LoginAsync(
        ISender sender,
        HttpContext httpContext,
        [FromBody] LoginRequest request)
    {
        var result = await sender.Send(new LoginCommand(request));

        return Results.Ok(new
        {
            accessToken = result.AccessToken,
            accessTokenExpiresAt = result.ExpiresAt,
            user = result.User
        });
    }

    private static async Task<IResult> RegisterAsync(
        ISender sender,
        [FromBody] RegisterInfo registerInfo)
    {
        await sender.Send(new RegisterCommand(registerInfo));
        return Results.NoContent();
    }

    private static async Task<IResult> VerifyRegisterOtpAsync(
        ISender sender,
        [FromBody] VerifyRegisterOtpRequest request)
    {
        await sender.Send(new VerifyRegisterOtpCommand(request));
        return Results.NoContent();
    }

    private static async Task<IResult> LogoutAsync(
        ISender sender,
        HttpContext httpContext)
    {
        var refreshToken = httpContext.Request.Cookies["rt"];

        if (string.IsNullOrWhiteSpace(refreshToken))
            return Results.Unauthorized();

        await sender.Send(new LogoutCommand(refreshToken));

        return Results.NoContent();
    }

    private static async Task<IResult> ResetPasswordAsync(
        ISender sender,
        [FromBody] ResetPasswordRequest request)
    {
        await sender.Send(new ResetPasswordCommand(request));
        return Results.NoContent();
    }

    private static async Task<IResult> VerifyResetPasswordOtpAsync(
        ISender sender,
        [FromBody] VerifyResetPasswordOtpRequest request)
    {
        await sender.Send(new VerifyResetPasswordOtpCommand(request));
        return Results.NoContent();
    }

    private static async Task<IResult> ChangePasswordAsync(
        ISender sender,
        ICurrentUser currentUser,
        [FromBody] ChangePasswordRequest request)
    {
        await sender.Send(new ChangePasswordCommand(currentUser.UserId, request));
        return Results.NoContent();
    }

    private static async Task<IResult> RefreshAccessTokenAsync(
        ISender sender,
        HttpContext httpContext)
    {
        var refreshToken = httpContext.Request.Cookies["rt"];

        if (string.IsNullOrWhiteSpace(refreshToken))
            return Results.Unauthorized();

        var result = await sender.Send(new RefreshAccessTokenCommand(refreshToken));

        return Results.Ok(result);
    }
}