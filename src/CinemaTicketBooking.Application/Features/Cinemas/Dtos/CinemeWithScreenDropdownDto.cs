namespace CinemaTicketBooking.Application.Features.Cinemas.Dtos;

public sealed record CinemaWithScreensDropdownDto(
    Guid Id,
    string Name,
    IReadOnlyList<ScreenDropdownDto> Screens
);

public sealed record ScreenDropdownDto(
    Guid Id,
    string Code,
    ScreenType ScreenType
);
