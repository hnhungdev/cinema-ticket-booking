namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(ApplicationUser user, IList<string> roles, IEnumerable<string> permissions);
}
