using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CinemaTicketBooking.Application.Common.Options;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Infrastructure.Payments.Momo;
using CinemaTicketBooking.Infrastructure.Payments.Vnpay;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace CinemaTicketBooking.IntegrationTests.Payments;

public class PaymentSignatureTests
{
    [Fact]
    public async Task Vnpay_CreatePayment_ShouldUseConfiguredReturnPath()
    {
        var service = new VnpayPaymentService(
            Options.Create(new VnpayOptions
            {
                TmnCode = "test-merchant",
                HashSecret = "test-secret",
                PaymentBaseUrl = "https://sandbox.vnpayment.vn/payment",
                PublicBaseUrl = "https://api.example",
                ReturnPath = "/configured/vnpay-return"
            }),
            Mock.Of<ICurrentRequestContext>(context => context.IpAddress == "127.0.0.1"),
            new BookingTimingOptions());

        var result = await service.CreatePaymentAsync(new CreatePaymentRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100_000,
            "Test booking"));

        result.Success.Should().BeTrue();
        service.IsAvailable.Should().BeTrue();
        result.PaymentUrl.Should().Contain(
            "vnp_ReturnUrl=https%3A%2F%2Fapi.example%2Fconfigured%2Fvnpay-return");
    }

    [Fact]
    public async Task Momo_CreatePayment_ShouldUseConfiguredReturnPath()
    {
        var handler = new CapturingHttpMessageHandler();
        var client = new HttpClient(handler);
        var httpClientFactory = Mock.Of<IHttpClientFactory>(
            factory => factory.CreateClient(nameof(MomoPaymentService)) == client);
        var service = new MomoPaymentService(
            Options.Create(new MomoOptions
            {
                PartnerCode = "test-partner",
                AccessKey = "test-access",
                SecretKey = "test-secret",
                CreateEndpoint = "https://momo.example/create",
                PublicBaseUrl = "https://api.example",
                IpnPath = "/configured/momo-ipn",
                ReturnPath = "/configured/momo-return"
            }),
            httpClientFactory,
            Mock.Of<ILogger<MomoPaymentService>>());

        var result = await service.CreatePaymentAsync(new CreatePaymentRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100_000,
            "Test booking"));

        result.Success.Should().BeTrue();
        service.IsAvailable.Should().BeTrue();
        using var requestBody = JsonDocument.Parse(handler.RequestBody!);
        requestBody.RootElement.GetProperty("redirectUrl").GetString()
            .Should().Be("https://api.example/configured/momo-return");
        requestBody.RootElement.GetProperty("ipnUrl").GetString()
            .Should().Be("https://api.example/configured/momo-ipn");
    }

    [Fact]
    public async Task Vnpay_WhenSignatureIsMissing_ShouldNotBeVerified()
    {
        var service = new VnpayPaymentService(
            Options.Create(new VnpayOptions { HashSecret = "test-secret" }),
            Mock.Of<ICurrentRequestContext>(),
            new BookingTimingOptions());

        var result = await service.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "TXN-TEST",
            new Dictionary<string, string> { ["vnp_ResponseCode"] = "00" }));

        result.IsVerified.Should().BeFalse();
    }

    [Fact]
    public void Vnpay_IsUnavailable_WhenCredentialsAreMissing()
    {
        var service = new VnpayPaymentService(
            Options.Create(new VnpayOptions()),
            Mock.Of<ICurrentRequestContext>(),
            new BookingTimingOptions());

        service.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task Vnpay_WhenSignatureIsValid_ShouldVerifySuccessfulPayment()
    {
        const string secret = "test-secret";
        var parameters = new Dictionary<string, string>
        {
            ["vnp_Amount"] = "10000000",
            ["vnp_ResponseCode"] = "00",
            ["vnp_TxnRef"] = "TXN-TEST",
            ["vnp_TransactionStatus"] = "00"
        };
        parameters["vnp_SecureHash"] = CreateVnpaySignature(parameters, secret);
        var service = new VnpayPaymentService(
            Options.Create(new VnpayOptions { HashSecret = secret }),
            Mock.Of<ICurrentRequestContext>(),
            new BookingTimingOptions());

        var result = await service.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "TXN-TEST",
            parameters));

        result.IsVerified.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
        result.Amount.Should().Be(100_000m);
        result.GatewayTransactionId.Should().Be("TXN-TEST");
    }

    [Fact]
    public async Task Vnpay_WhenSignedAmountIsChanged_ShouldNotBeVerified()
    {
        const string secret = "test-secret";
        var parameters = new Dictionary<string, string>
        {
            ["vnp_Amount"] = "10000000",
            ["vnp_ResponseCode"] = "00",
            ["vnp_TxnRef"] = "TXN-TEST",
            ["vnp_TransactionStatus"] = "00"
        };
        parameters["vnp_SecureHash"] = CreateVnpaySignature(parameters, secret);
        parameters["vnp_Amount"] = "1";
        var service = new VnpayPaymentService(
            Options.Create(new VnpayOptions { HashSecret = secret }),
            Mock.Of<ICurrentRequestContext>(),
            new BookingTimingOptions());

        var result = await service.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "TXN-TEST",
            parameters));

        result.IsVerified.Should().BeFalse();
    }

    [Fact]
    public async Task Momo_WhenSignatureIsInvalid_ShouldNotBeVerified()
    {
        var service = new MomoPaymentService(
            Options.Create(new MomoOptions
            {
                PartnerCode = "test-partner",
                AccessKey = "test-access",
                SecretKey = "test-secret",
                CreateEndpoint = "https://momo.example/create"
            }),
            Mock.Of<IHttpClientFactory>(),
            Mock.Of<ILogger<MomoPaymentService>>());

        var result = await service.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "TXN-TEST",
            new Dictionary<string, string>
            {
                ["signature"] = "invalid",
                ["amount"] = "100",
                ["orderId"] = "TXN-TEST",
                ["resultCode"] = "0"
            }));

        result.IsVerified.Should().BeFalse();
    }

    [Fact]
    public async Task Momo_WhenSignatureIsValid_ShouldVerifySuccessfulPayment()
    {
        const string accessKey = "test-access";
        const string secret = "test-secret";
        var parameters = CreateMomoCallbackParameters();
        parameters["signature"] = CreateMomoSignature(parameters, accessKey, secret);
        var service = new MomoPaymentService(
            Options.Create(new MomoOptions
            {
                PartnerCode = "test-partner",
                AccessKey = accessKey,
                SecretKey = secret,
                CreateEndpoint = "https://momo.example/create"
            }),
            Mock.Of<IHttpClientFactory>(),
            Mock.Of<ILogger<MomoPaymentService>>());

        var result = await service.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "TXN-TEST",
            parameters));

        result.IsVerified.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
        result.Amount.Should().Be(100_000m);
        result.GatewayTransactionId.Should().Be("TXN-TEST");
    }

    [Fact]
    public async Task Momo_WhenSignedAmountIsChanged_ShouldNotBeVerified()
    {
        const string accessKey = "test-access";
        const string secret = "test-secret";
        var parameters = CreateMomoCallbackParameters();
        parameters["signature"] = CreateMomoSignature(parameters, accessKey, secret);
        parameters["amount"] = "1";
        var service = new MomoPaymentService(
            Options.Create(new MomoOptions
            {
                PartnerCode = "test-partner",
                AccessKey = accessKey,
                SecretKey = secret,
                CreateEndpoint = "https://momo.example/create"
            }),
            Mock.Of<IHttpClientFactory>(),
            Mock.Of<ILogger<MomoPaymentService>>());

        var result = await service.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "TXN-TEST",
            parameters));

        result.IsVerified.Should().BeFalse();
    }

    [Fact]
    public void Momo_IsUnavailable_WhenPlaceholderCredentialsAreConfigured()
    {
        var service = new MomoPaymentService(
            Options.Create(new MomoOptions
            {
                PartnerCode = "YOUR_MOMO_PARTNER_CODE",
                AccessKey = "YOUR_MOMO_ACCESS_KEY",
                SecretKey = "YOUR_MOMO_SECRET_KEY",
                CreateEndpoint = "https://momo.example/create",
                PublicBaseUrl = "https://api.example"
            }),
            Mock.Of<IHttpClientFactory>(),
            Mock.Of<ILogger<MomoPaymentService>>());

        service.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void PaymentServiceFactory_ShouldOnlyListAvailableGateways()
    {
        var availableGateway = new Mock<IPaymentService>();
        availableGateway.Setup(gateway => gateway.Method).Returns(PaymentMethod.VnPay);
        availableGateway.Setup(gateway => gateway.IsAvailable).Returns(true);

        var unavailableGateway = new Mock<IPaymentService>();
        unavailableGateway.Setup(gateway => gateway.Method).Returns(PaymentMethod.Momo);
        unavailableGateway.Setup(gateway => gateway.IsAvailable).Returns(false);

        var factory = new PaymentServiceFactory(
            [availableGateway.Object, unavailableGateway.Object]);

        factory.GetAvailableOptions()
            .Select(option => option.Method)
            .Should()
            .Equal(nameof(PaymentMethod.VnPay));
    }

    private static Dictionary<string, string> CreateMomoCallbackParameters()
    {
        return new Dictionary<string, string>
        {
            ["amount"] = "100000",
            ["extraData"] = string.Empty,
            ["message"] = "Successful.",
            ["orderId"] = "TXN-TEST",
            ["orderInfo"] = "Test booking",
            ["orderType"] = "momo_wallet",
            ["partnerCode"] = "test-partner",
            ["payType"] = "qr",
            ["requestId"] = "REQUEST-TEST",
            ["responseTime"] = "1730000000000",
            ["resultCode"] = "0",
            ["transId"] = "123456789"
        };
    }

    private static string CreateVnpaySignature(
        IReadOnlyDictionary<string, string> parameters,
        string secret)
    {
        var canonicalData = string.Join("&", parameters
            .Where(parameter => !string.IsNullOrWhiteSpace(parameter.Key)
                                && !string.IsNullOrWhiteSpace(parameter.Value))
            .OrderBy(parameter => parameter.Key, StringComparer.Ordinal)
            .Select(parameter =>
                $"{WebUtility.UrlEncode(parameter.Key)}={WebUtility.UrlEncode(parameter.Value)}"));
        return Convert.ToHexString(HMACSHA512.HashData(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(canonicalData)))
            .ToLowerInvariant();
    }

    private static string CreateMomoSignature(
        IReadOnlyDictionary<string, string> parameters,
        string accessKey,
        string secret)
    {
        string[] fields =
        [
            "accessKey",
            "amount",
            "extraData",
            "message",
            "orderId",
            "orderInfo",
            "orderType",
            "partnerCode",
            "payType",
            "requestId",
            "responseTime",
            "resultCode",
            "transId"
        ];
        var rawData = string.Join("&", fields.Select(field =>
        {
            var value = field == "accessKey"
                ? accessKey
                : parameters.TryGetValue(field, out var parameterValue)
                    ? parameterValue
                    : string.Empty;
            return $"{field}={value}";
        }));
        return Convert.ToHexString(HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(rawData)))
            .ToLowerInvariant();
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    resultCode = 0,
                    payUrl = "https://momo.example/payment",
                    orderId = "MOMO-TEST"
                })
            };
        }
    }
}
