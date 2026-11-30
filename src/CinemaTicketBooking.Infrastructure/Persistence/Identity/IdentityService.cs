using Microsoft.AspNetCore.Identity;
using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Common.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using CinemaTicketBooking.Application.Common.Exceptions;

namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public sealed class IdentityService : IIdentityService
{
    public const string CustomerRole = "Customer";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtTokenService _jwt;
    private readonly IRefreshTokenService _refresh;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly RefreshTokenOptions _refreshOptions;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtTokenService jwt,
        IRefreshTokenService refresh,
        IHttpContextAccessor httpContextAccessor,
        IOptions<RefreshTokenOptions> refreshOptions)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _jwt = jwt;
        _refresh = refresh;
        _httpContextAccessor = httpContextAccessor;
        _refreshOptions = refreshOptions.Value;
    }

    public async Task<LoginResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken ct = default)
    {
        if (await _userManager.FindByEmailAsync(request.Email) is not null)
            throw new ClientValidationException("Email is already registered.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            FullName = request.FullName
        };

        var create = await _userManager.CreateAsync(user, request.Password);

        if (!create.Succeeded)
            throw new ClientValidationException("Failed to create user.");

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            CustomerRole);

        if (!roleResult.Succeeded)
            throw new ClientValidationException("Failed to assign user to role.");

        return await IssueTokensAsync(user.Id, ct);
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedException("Invalid email or password.");

        var check = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: false);

        if (!check.Succeeded)
            throw new UnauthorizedException("Invalid email or password.");

        return await IssueTokensAsync(user.Id, ct);
    }

    public async Task<LoginResponse> RefreshAsync(
        string refreshToken,
        CancellationToken ct = default)
    {
        var existing = await _refresh.ValidateAsync(refreshToken, ct);

        if (existing is null)
            throw new UnauthorizedException("Invalid refresh token.");

        var rotated = await _refresh.RotateAsync(refreshToken, ct);

        if (rotated is null)
            throw new UnauthorizedException("Failed to rotate refresh token.");

        var user = await _userManager.FindByIdAsync(
            existing.UserId.ToString());

        if (user is null)
            throw new NotFoundException("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsForRolesAsync(roles);

        var (access, expiresAt) =
            _jwt.GenerateAccessToken(user, roles, permissions);

        AppendRefreshCookie(rotated.Value.RawToken);

        return new LoginResponse
        {
            AccessToken = access,
            RefreshToken = rotated.Value.RawToken,
            ExpiresAt = expiresAt,
            User = ToUserInfo(user, roles, permissions)
        };
    }

    public Task LogoutAsync(
        string refreshToken,
        CancellationToken ct = default)
    {
        ClearRefreshCookie();

        return _refresh.RevokeAsync(refreshToken, ct);
    }

    public async Task ResetPasswordAsync(
        string email,
        string newPassword,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email)
            ?? throw new NotFoundException("User not found.");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(
            user,
            token,
            newPassword);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(x => x.Description);

            throw new ClientValidationException(string.Join(" ", errors));
        }
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        var result = await _userManager.ChangePasswordAsync(
            user,
            currentPassword,
            newPassword);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(x => x.Description);

            throw new ClientValidationException(string.Join(" ", errors));
        }
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email);

        return user is not null;
    }

    public async Task<LoginResponse> IssueTokensAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsForRolesAsync(roles);

        var (access, expiresAt) = _jwt.GenerateAccessToken(user, roles, permissions);

        var (refresh, _) = await _refresh.IssueAsync(user.Id, ct);

        AppendRefreshCookie(refresh);

        return new LoginResponse
        {
            AccessToken = access,
            RefreshToken = refresh,
            ExpiresAt = expiresAt,
            User = ToUserInfo(user, roles, permissions)
        };
    }

    public async Task<UserInfo> GetUserInfoAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsForRolesAsync(roles);

        return ToUserInfo(user, roles, permissions);
    }

    private async Task<IReadOnlyList<string>> GetPermissionsForRolesAsync(IEnumerable<string> roles)
    {
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var roleName in roles)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role != null)
            {
                var roleClaims = await _roleManager.GetClaimsAsync(role);
                foreach (var claim in roleClaims.Where(c => c.Type == PermissionNames.ClaimType))
                {
                    permissions.Add(claim.Value);
                }
            }
        }
        return permissions.ToArray();
    }

    internal static UserInfo ToUserInfo(
        ApplicationUser user,
        IList<string> roles,
        IEnumerable<string> permissions)
    {
        return new UserInfo
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles.ToArray(),
            Permissions = permissions.ToArray()
        };
    }

    private void ClearRefreshCookie()
    {
        var ctx = _httpContextAccessor.HttpContext;
        if (ctx is null)
            return;

        ctx.Response.Cookies.Delete(_refreshOptions.CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = _refreshOptions.CookieSecure,
            SameSite = _refreshOptions.CookieSameSite,
            Path = _refreshOptions.CookiePath
        });
    }

    private void AppendRefreshCookie(string rawRefresh)
    {
        var ctx = _httpContextAccessor.HttpContext;
        if (ctx is null)
            return;

        ctx.Response.Cookies.Append(_refreshOptions.CookieName, rawRefresh, new CookieOptions
        {
            HttpOnly = true,
            Secure = _refreshOptions.CookieSecure,
            SameSite = _refreshOptions.CookieSameSite,
            Path = _refreshOptions.CookiePath,
            MaxAge = TimeSpan.FromDays(_refreshOptions.DaysValid),
            IsEssential = true
        });
    }
}
