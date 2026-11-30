using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Application.Common.Exceptions;

public sealed class PaymentServiceFactory : IPaymentServiceFactory
{
    private readonly Dictionary<PaymentMethod, IPaymentService> _services;

    public PaymentServiceFactory(IEnumerable<IPaymentService> services)
    {
        foreach (var service in services)
        {
            Console.WriteLine($"{service.Method} - {service.GetType().Name}");
        }

        _services = services.ToDictionary(x => x.Method);
    }

    public IPaymentService GetService(PaymentMethod method)
    {
        if (!_services.TryGetValue(method, out var service))
            throw new ClientValidationException(
                $"Payment method '{method}' is not available.");

        if (!service.IsAvailable)
            throw new ClientValidationException(
                $"Payment method '{method}' is not available.");

        return service;
    }

    public IReadOnlyList<PaymentGatewayOptionDto> GetAvailableOptions()
    {
        return _services.Values
            .Where(x => x.IsAvailable)
            .Select(x => new PaymentGatewayOptionDto(
                x.Method.ToString(),
                x.Method == PaymentMethod.Mock
                    ? "Mock (Development)"
                    : x.Method.ToString(),
                x.RedirectBehavior,
                x.Icon))
            .ToList();
    }
}