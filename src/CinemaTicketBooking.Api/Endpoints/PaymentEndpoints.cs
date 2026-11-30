using System.Text.Json;
using CinemaTicketBooking.Application.Features.Bookings.Commands;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Queries;
using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Abstractions.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

namespace CinemaTicketBooking.Api.Endpoints;

public class PaymentEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payments")
            .WithTags("Payments");

        group.MapGet("/gateways", GetAvailableGateways)
            .AllowAnonymous();

        group.MapGet("/vnpay-return", VnpayReturnAsync)
            .AllowAnonymous();

        group.MapGet("/vnpay-ipn", VnpayIpnAsync)
            .AllowAnonymous();

        group.MapGet("/momo-return", MomoReturnAsync)
            .AllowAnonymous();

        group.MapPost("/momo-ipn", MomoIpnAsync)
            .AllowAnonymous();

        group.MapGet("/result", GetPaymentResultAsync)
            .WithName("GetPaymentResult")
            .WithSummary("Get a payment result for the authenticated booking owner")
            .Produces<PaymentResultDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        if (app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            group.MapPost("/mock/complete", CompleteMockPaymentAsync)
                .WithName("CompleteMockPayment")
                .WithSummary("Complete a development-only mock payment")
                .Produces<VerifyPaymentResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status404NotFound);
        }
    }


    private static async Task<IResult> GetAvailableGateways(
        ISender sender)
    {
        var gateways = await sender.Send(new GetAvailableGatewaysQuery(), default);
        return Results.Ok(gateways);
    }

    private static async Task<IResult> VnpayReturnAsync(
        ISender sender,
        IConfiguration cfg,
        HttpRequest request)
    {
        var resultUrl = cfg["VnPay:FrontendResultUrl"] ?? "http://localhost:5173/payment-result";

        var txnRef = request.Query["vnp_TxnRef"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(txnRef))
        {
            return Results.Redirect(resultUrl);
        }

        var gatewayParams = request.Query.ToDictionary(
            x => x.Key,
            x => x.Value.ToString());

        await sender.Send(new VerifyPaymentCommand
        {
            GatewayTransactionId = txnRef,
            GatewayResponseParams = gatewayParams
        });

        var separator = resultUrl.Contains('?') ? "&" : "?";
        return Results.Redirect($"{resultUrl}{separator}txnRef={Uri.EscapeDataString(txnRef)}");
    }

    private static async Task<IResult> VnpayIpnAsync(
        ISender sender,
        HttpRequest request,
        ILogger<PaymentEndpoints> logger,
        CancellationToken ct)
    {
        var txnRef = request.Query["vnp_TxnRef"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(txnRef))
        {
            return Results.Ok(new { RspCode = "01", Message = "Order not found" });
        }

        var gatewayParams = request.Query.ToDictionary(
            x => x.Key,
            x => x.Value.ToString());

        try
        {
            var result = await sender.Send(new VerifyPaymentCommand
            {
                GatewayTransactionId = txnRef,
                GatewayResponseParams = gatewayParams
            }, ct);

            if (!result.IsVerified)
            {
                return Results.Ok(new { RspCode = "97", Message = "Invalid signature" });
            }

            if (result.IsSuccess)
            {
                return Results.Ok(new { RspCode = "00", Message = "Confirm Success" });
            }

            return Results.Ok(new { RspCode = "02", Message = "Order already processed or failed" });
        }
        catch (NotFoundException)
        {
            return Results.Ok(new { RspCode = "01", Message = "Order not found" });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process VNPay IPN for transaction {TransactionReference}", txnRef);
            return Results.Ok(new { RspCode = "99", Message = "Internal error" });
        }
    }

    private static async Task<IResult> MomoReturnAsync(
        ISender sender,
        IConfiguration cfg,
        HttpRequest request)
    {
        var resultUrl = cfg["Momo:FrontendResultUrl"] ?? "http://localhost:5173/payment-result";

        var txnRef = request.Query["orderId"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(txnRef))
        {
            return Results.Redirect(resultUrl);
        }

        var gatewayParams = request.Query
            .ToDictionary(
                x => x.Key,
                x => x.Value.ToString());

        await sender.Send(new VerifyPaymentCommand
        {
            GatewayTransactionId = txnRef,
            GatewayResponseParams = gatewayParams
        });

        var separator = resultUrl.Contains('?') ? "&" : "?";
        return Results.Redirect($"{resultUrl}{separator}txnRef={Uri.EscapeDataString(txnRef)}");
    }

    private static async Task<IResult> MomoIpnAsync(
        ISender sender,
        HttpRequest request,
        ILogger<PaymentEndpoints> logger,
        CancellationToken ct)
    {
        using var reader = new StreamReader(request.Body);
        var body = await reader.ReadToEndAsync(ct);

        var gatewayParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(body))
        {
            using var doc = JsonDocument.Parse(body);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                gatewayParams[prop.Name] = prop.Value.ToString();
            }
        }

        if (!gatewayParams.TryGetValue("orderId", out var orderId) || string.IsNullOrWhiteSpace(orderId))
        {
            return Results.BadRequest(new { resultCode = 1, message = "Missing orderId" });
        }

        try
        {
            var result = await sender.Send(new VerifyPaymentCommand
            {
                GatewayTransactionId = orderId,
                GatewayResponseParams = gatewayParams
            }, ct);

            if (!result.IsVerified)
            {
                return Results.Ok(new { resultCode = 1, message = "Invalid payment callback" });
            }

            return Results.NoContent();
        }
        catch (NotFoundException)
        {
            return Results.Ok(new { resultCode = 1, message = "Order not found" });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process Momo IPN for transaction {TransactionReference}", orderId);
            return Results.Ok(new { resultCode = 99, message = "Internal error" });
        }
    }

    public static async Task<IResult> GetPaymentResultAsync(
        ISender sender,
        ICurrentUser currentUser,
        [FromQuery] string txnRef,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetPaymentResultQuery(txnRef, currentUser.UserId),
            ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> CompleteMockPaymentAsync(
        ISender sender,
        [FromBody] CompleteMockPaymentRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.GatewayTransactionId))
        {
            return Results.BadRequest(new { message = "Gateway transaction ID is required." });
        }

        var result = await sender.Send(new VerifyPaymentCommand
        {
            GatewayTransactionId = request.GatewayTransactionId,
            GatewayResponseParams = new Dictionary<string, string>
            {
                ["mock_success"] = request.Succeed.ToString()
            }
        }, ct);

        return Results.Ok(result);
    }
}

/// <summary>Development-only outcome to apply to a mock payment.</summary>
public sealed record CompleteMockPaymentRequest(
    string GatewayTransactionId,
    bool Succeed);

