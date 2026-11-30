namespace CinemaTicketBooking.Application.Common.CQRS;

public interface ICommand : IRequest, ICommand<Unit>
{
    
}

public interface ICommand<out TResponse> : IRequest<TResponse>
{
    
}
