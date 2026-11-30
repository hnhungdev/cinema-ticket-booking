using System.Net;
using System.Net.Http.Json;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Infrastructure.Payments.Mock;
using CinemaTicketBooking.IntegrationTests.Common;

namespace CinemaTicketBooking.IntegrationTests.Payments;

public class MockPaymentGatewayTests
{
    private readonly MockPaymentGateway _gateway = new();

    [Fact]
    public async Task CreatePayment_ShouldReturnDevelopmentPageAndUniqueAttemptReference()
    {
        var attemptId = Guid.NewGuid();

        var result = await _gateway.CreatePaymentAsync(new CreatePaymentRequest(
            Guid.NewGuid(),
            attemptId,
            125_000m,
            "Test booking"));

        result.Success.Should().BeTrue();
        result.GatewayTransactionId.Should().Be($"MOCK-{attemptId:N}");
        result.PaymentUrl.Should().Be($"/mock-payment?txnRef=MOCK-{attemptId:N}");
        result.RedirectBehavior.Should().Be(PaymentRedirectBehavior.Redirect);
    }

    [Fact]
    public async Task ConfirmPayment_WhenSuccessful_ShouldUseServerExpectedAmount()
    {
        var result = await _gateway.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "MOCK-TXN",
            new Dictionary<string, string> { ["mock_success"] = "True" },
            ExpectedAmount: 125_000m));

        result.IsVerified.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
        result.Amount.Should().Be(125_000m);
    }

    [Fact]
    public async Task ConfirmPayment_WhenFailed_ShouldReturnVerifiedFailure()
    {
        var result = await _gateway.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "MOCK-TXN",
            new Dictionary<string, string> { ["mock_success"] = "False" },
            ExpectedAmount: 125_000m));

        result.IsVerified.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Amount.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmPayment_WhenOutcomeIsInvalid_ShouldNotBeVerified()
    {
        var result = await _gateway.ConfirmPaymentAsync(new ConfirmPaymentRequest(
            Guid.NewGuid(),
            "MOCK-TXN",
            new Dictionary<string, string> { ["mock_success"] = "unknown" },
            ExpectedAmount: 125_000m));

        result.IsVerified.Should().BeFalse();
        result.IsSuccess.Should().BeFalse();
    }
}

public class MockPaymentEndpointEnvironmentTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public MockPaymentEndpointEnvironmentTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CompleteMockPayment_WhenEnvironmentIsTesting_ShouldNotBeMapped()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/payments/mock/complete",
            new { gatewayTransactionId = "MOCK-TXN", succeed = true });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
