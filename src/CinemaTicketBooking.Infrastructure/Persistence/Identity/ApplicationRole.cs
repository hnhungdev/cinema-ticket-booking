using Microsoft.AspNetCore.Identity;

namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public class ApplicationRole : IdentityRole<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}