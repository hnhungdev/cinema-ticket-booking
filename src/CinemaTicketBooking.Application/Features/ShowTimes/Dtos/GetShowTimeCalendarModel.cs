namespace CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

public class ShowTimeCalendarModel
{
    public DateOnly SelectedDate { get; set; }
    public Guid ShowtimeId { get; set; }

    public Guid CinemaId { get; set; }
    public string CinemaName { get; set; } = string.Empty;

    public Guid ScreenId { get; set; }
    public string ScreenCode { get; set; } = string.Empty;
    public ScreenType ScreenType { get; set; }

    public Guid MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
}