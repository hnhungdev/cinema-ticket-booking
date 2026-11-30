namespace CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

public class GetShowTimesRequest
{
    public Guid? CinemaId { get; set; }
    public Guid? MovieId { get; set; }
    public Guid? ScreenId { get; set; }
    public DateOnly? Date { get; set; }
}