namespace CinemaTicketBooking.Application.Features.ShowTimes.Dtos;

public class GetShowTimeCalendarRequest
{
    public DateOnly Date { get; set; } 
    public Guid? CinemaId { get; set; }
}