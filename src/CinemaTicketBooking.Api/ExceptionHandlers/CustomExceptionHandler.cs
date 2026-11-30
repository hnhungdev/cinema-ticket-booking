using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace CinemaTicketBooking.Api.ExceptionHandlers;

public sealed class CustomExceptionHandler(
    ILogger<CustomExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken ct)
    {
        ProblemDetails problemDetails;

        switch (exception)
        {
            case ValidationException ex:

                var validationErrors = ex.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g
                            .Select(x => x.ErrorMessage)
                            .ToArray());

                var validationProblem =
                    new ValidationProblemDetails(validationErrors)
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Validation failed",
                        Instance = context.Request.Path
                    };

                context.Response.StatusCode = validationProblem.Status!.Value;

                await context.Response.WriteAsJsonAsync(
                    validationProblem,
                    ct);

                return true;

            case NotFoundException ex:

                problemDetails = new ProblemDetails
                {
                    Title = "Resource not found",
                    Detail = ex.Message,
                    Status = StatusCodes.Status404NotFound,
                    Instance = context.Request.Path
                };

                problemDetails.Extensions["errors"] = ex.Details;

                break;

            case UnauthorizedException ex:

                problemDetails = new ProblemDetails
                {
                    Title = "Unauthorized",
                    Detail = ex.Message,
                    Status = StatusCodes.Status401Unauthorized,
                    Instance = context.Request.Path
                };

                break;

            case NoPermissionException ex:

                problemDetails = new ProblemDetails
                {
                    Title = "Forbidden",
                    Detail = ex.Message,
                    Status = StatusCodes.Status403Forbidden,
                    Instance = context.Request.Path
                };

                break;

            case ClientValidationException ex:

                problemDetails = new ProblemDetails
                {
                    Title = "Client validation failed",
                    Detail = ex.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Instance = context.Request.Path
                };

                problemDetails.Extensions["errors"] = ex.Details;

                break;

            case DomainException ex:

                problemDetails = new ProblemDetails
                {
                    Title = "Business rule violation",
                    Detail = ex.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Instance = context.Request.Path
                };

                break;

            case Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException:

                problemDetails = new ProblemDetails
                {
                    Title = "Concurrency Conflict",
                    Detail = "The seat or resource was modified by another operation. Please refresh and try again.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = context.Request.Path
                };

                break;

            default:

                logger.LogError(
                    exception,
                    "Unhandled exception occurred");

                problemDetails = new ProblemDetails
                {
                    Title = "Internal server error",
                    Detail = "An unexpected error occurred.",
                    Status = StatusCodes.Status500InternalServerError,
                    Instance = context.Request.Path
                };

                break;
        }

        context.Response.StatusCode =
            problemDetails.Status ?? 500;

        await context.Response.WriteAsJsonAsync(
            problemDetails,
            ct);

        return true;
    }
}