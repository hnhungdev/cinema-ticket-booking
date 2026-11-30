using System.Globalization;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace CinemaTicketBooking.Infrastructure.Payments.Vnpay;

/// <summary>
/// VNPay gateway implementation for building payment URL and verifying callback signature.
/// </summary>
public sealed class VnpayPaymentService(IOptions<VnpayOptions> options,
    ICurrentRequestContext currentRequestContext,
    BookingTimingOptions timingOptions) : IPaymentService
{
    private readonly VnpayOptions _options = options.Value;
    private readonly ICurrentRequestContext _currentRequestContext = currentRequestContext;
    private readonly BookingTimingOptions _timingOptions = timingOptions;
    private static readonly TimeZoneInfo VietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
    private const string GatewayIcon = "/assets/vnpay-logo.png";

    public PaymentMethod Method => PaymentMethod.VnPay;
    public bool IsAvailable =>
        IsConfiguredValue(_options.TmnCode)
        && IsConfiguredValue(_options.HashSecret)
        && IsHttpUrl(_options.PaymentBaseUrl)
        && BuildPublicUrl(_options.PublicBaseUrl, _options.ReturnPath) is not null;
    public PaymentRedirectBehavior RedirectBehavior => PaymentRedirectBehavior.Redirect;
    public string Icon => GatewayIcon;

    /// <summary>
    /// Creates a signed VNPay payment URL.
    /// </summary>
    public Task<CreatePaymentResult> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken ct = default)
    {
        // 1. Validate gateway configuration.
        if (!IsConfiguredValue(_options.TmnCode)
            || !IsConfiguredValue(_options.HashSecret)
            || !IsHttpUrl(_options.PaymentBaseUrl))
        {
            return Task.FromResult(new CreatePaymentResult(
                Success: false,
                PaymentUrl: string.Empty,
                GatewayTransactionId: string.Empty,
                RedirectBehavior: RedirectBehavior,
                ErrorMessage: "VNPay is not configured."));
        }

        var returnUrl = BuildPublicUrl(_options.PublicBaseUrl, _options.ReturnPath);
        if (returnUrl is null)
        {
            return Task.FromResult(new CreatePaymentResult(
                Success: false,
                PaymentUrl: string.Empty,
                GatewayTransactionId: string.Empty,
                RedirectBehavior: RedirectBehavior,
                ErrorMessage: "VNPay public base URL or return path is not configured correctly."));
        }

        // 2. Build VNPay parameters.
        var txnRef = BuildTxnRef(request.PaymentAttemptId);
        var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, VietnamTimeZone);
        var expireAt = now.AddMinutes(_timingOptions.PaymentExpirationMinutes);
        var amount = Convert.ToInt64(decimal.Round(request.Amount * 100m, 0, MidpointRounding.AwayFromZero));

        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = _options.Version,
            ["vnp_Command"] = _options.Command,
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_Amount"] = amount.ToString(CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_ExpireDate"] = expireAt.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = _options.CurrCode,
            ["vnp_IpAddr"] = _currentRequestContext.IpAddress,
            ["vnp_Locale"] = _options.Locale,
            ["vnp_OrderInfo"] = request.OrderDescription,
            ["vnp_OrderType"] = _options.OrderType,
            ["vnp_ReturnUrl"] = returnUrl,
            ["vnp_TxnRef"] = txnRef
        };

        // 3. Sign and compose payment URL.
        var canonicalData = VnpayHashing.BuildCanonicalQuery(parameters);
        var secureHash = VnpayHashing.ComputeSignature(canonicalData, _options.HashSecret);
        var paymentUrl = $"{_options.PaymentBaseUrl}?{canonicalData}&vnp_SecureHash={secureHash}";

        return Task.FromResult(new CreatePaymentResult(
            Success: true,
            PaymentUrl: paymentUrl,
            GatewayTransactionId: txnRef,
            RedirectBehavior: RedirectBehavior));
    }

    /// <summary>
    /// Verifies VNPay callback signature and payment status.
    /// </summary>
    public Task<ConfirmPaymentResult> ConfirmPaymentAsync(ConfirmPaymentRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.HashSecret))
        {
            return Task.FromResult(new ConfirmPaymentResult(
                IsVerified: false,
                IsSuccess: false,
                BookingId: request.BookingId,
                GatewayTransactionId: request.GatewayTransactionId,
                ErrorMessage: "VNPay hash secret is missing."));
        }

        // 1. Check secure hash exists.
        if (!request.GatewayResponseParams.TryGetValue("vnp_SecureHash", out var receivedSignature)
            || string.IsNullOrWhiteSpace(receivedSignature))
        {
            return Task.FromResult(new ConfirmPaymentResult(
                IsVerified: false,
                IsSuccess: false,
                BookingId: request.BookingId,
                GatewayTransactionId: request.GatewayTransactionId,
                ErrorMessage: "Invalid payment signature."));
        }

        // 2. Recompute signature from returned parameters.
        var canonicalData = VnpayHashing.BuildCanonicalQuery(request.GatewayResponseParams
            .Where(x => x.Key != "vnp_SecureHash" && x.Key != "vnp_SecureHashType"));
        var expectedSignature = VnpayHashing.ComputeSignature(canonicalData, _options.HashSecret);
        var isSignatureValid = string.Equals(expectedSignature, receivedSignature, StringComparison.OrdinalIgnoreCase);
        if (!isSignatureValid)
        {
            return Task.FromResult(new ConfirmPaymentResult(
                IsVerified: false,
                IsSuccess: false,
                BookingId: request.BookingId,
                GatewayTransactionId: request.GatewayTransactionId,
                ErrorMessage: "Invalid payment signature."));
        }

        // 3. Validate VNPay response status.
        request.GatewayResponseParams.TryGetValue("vnp_ResponseCode", out var responseCode);
        request.GatewayResponseParams.TryGetValue("vnp_TransactionStatus", out var transactionStatus);
        var isSuccess = string.Equals(responseCode, "00", StringComparison.Ordinal)
                        && (string.IsNullOrWhiteSpace(transactionStatus)
                            || string.Equals(transactionStatus, "00", StringComparison.Ordinal));
        var amount = request.GatewayResponseParams.TryGetValue("vnp_Amount", out var amountValue)
                     && long.TryParse(
                         amountValue,
                         NumberStyles.None,
                         CultureInfo.InvariantCulture,
                         out var gatewayAmount)
                     && gatewayAmount > 0
                     && gatewayAmount % 100 == 0
            ? gatewayAmount / 100m
            : (decimal?)null;

        var txnRef = request.GatewayResponseParams.TryGetValue("vnp_TxnRef", out var receivedTxnRef)
            ? receivedTxnRef
            : request.GatewayTransactionId;

        if (!isSuccess)
        {
            var failureCode = string.IsNullOrWhiteSpace(transactionStatus) ? responseCode : transactionStatus;
            return Task.FromResult(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: false,
                BookingId: request.BookingId,
                GatewayTransactionId: txnRef,
                ErrorMessage: $"Payment declined by VNPay ({failureCode ?? "unknown"})."));
        }

        if (amount is null)
        {
            return Task.FromResult(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: false,
                BookingId: request.BookingId,
                GatewayTransactionId: txnRef,
                ErrorMessage: "VNPay callback amount is missing or invalid."));
        }

        return Task.FromResult(new ConfirmPaymentResult(
            IsVerified: true,
            IsSuccess: true,
            BookingId: request.BookingId,
            GatewayTransactionId: txnRef,
            Amount: amount));
    }

    private static string BuildTxnRef(Guid paymentTransactionId)
    {
        return $"TXN-{paymentTransactionId.ToString("N", CultureInfo.InvariantCulture).ToUpperInvariant()}";
    }

    private static string? BuildPublicUrl(string baseUrl, string path)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(path)
            || !path.StartsWith("/", StringComparison.Ordinal)
            || path.StartsWith("//", StringComparison.Ordinal)
            || path.Contains('?')
            || path.Contains('#'))
        {
            return null;
        }

        return new Uri(baseUri, path).ToString();
    }

    private static bool IsConfiguredValue(string value)
    {
        return !string.IsNullOrWhiteSpace(value)
               && !value.Trim().StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
