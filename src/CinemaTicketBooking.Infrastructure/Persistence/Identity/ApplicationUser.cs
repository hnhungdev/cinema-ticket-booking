using Microsoft.AspNetCore.Identity;

namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
}
