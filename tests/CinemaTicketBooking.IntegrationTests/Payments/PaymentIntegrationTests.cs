using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaTicketBooking.Application.Common.Constants;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Infrastructure.Persistence;
using CinemaTicketBooking.Infrastructure.Persistence.Identity;
using CinemaTicketBooking.IntegrationTests.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CinemaTicketBooking.IntegrationTests.Payments;

public class PaymentIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public PaymentIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task VnpayIpn_WhenPaymentSucceeds_ShouldConfirmBookingAndMarkSeatSold()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();

        var customerId = Guid.NewGuid();
        var client = _factory.CreateClient();

        // Pre-lock seat
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));

        // Create Booking
        var booking = Booking.Create(
            customerId, "Customer Test", "customer@example.com",
            showTime.MovieId, "Movie Test",
            showTime.CinemaId, "Cinema Test",
            showTime.ScreenId, "SCREEN-01", ScreenType.TwoD,
            showTime.Id, showTime.ShowDate, showTime.StartAt);

        ReserveSeatForBooking(seatEntity, booking);
        booking.AddTicket(seatEntity);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        // Create PaymentAttempt
        const string gatewayTxnId = "VNPAY-SUCCESS-TXN-001";
        var transaction = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            DateTimeOffset.UtcNow.AddMinutes(15));
        booking.InitializePaymentAttempt(
            transaction.Id,
            gatewayTxnId,
            "https://sandbox.vnpayment.vn");
        await db.SaveChangesAsync();

        // Mock gateway confirmation success
        _factory.PaymentServiceMock
            .Setup(p => p.ConfirmPaymentAsync(It.IsAny<ConfirmPaymentRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: true,
                BookingId: booking.Id,
                GatewayTransactionId: gatewayTxnId,
                ErrorMessage: null,
                Amount: booking.TotalPrice));

        // Act: Call VNPay IPN webhook
        var ipnUrl = $"/api/payments/vnpay-ipn?vnp_TxnRef={gatewayTxnId}&vnp_ResponseCode=00&vnp_TransactionStatus=00";
        var response = await client.GetAsync(ipnUrl);

        // Assert HTTP response
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("rspCode").GetString().Should().Be("00");

        // Assert Database State
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var updatedTxn = await verifyDb.PaymentAttempts.FirstAsync(t => t.Id == transaction.Id);
        updatedTxn.Status.Should().Be(PaymentAttemptStatus.Success);
        updatedTxn.PaidAt.Should().NotBeNull();

        var updatedBooking = await verifyDb.Bookings.FirstAsync(b => b.Id == booking.Id);
        updatedBooking.BookingStatus.Should().Be(BookingStatus.Confirmed);
        updatedBooking.ConfirmedAt.Should().NotBeNull();
        updatedBooking.CheckInCode.Should().NotBeNullOrWhiteSpace();

        var updatedSeat = await verifyDb.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        updatedSeat.Status.Should().Be(ShowTimeSeatStatus.Sold);
        updatedSeat.BookingId.Should().Be(booking.Id);
    }

    [Fact]
    public async Task MomoIpn_WhenPaymentSucceeds_ShouldConfirmBookingAndMarkSeatSold()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();
        const string gatewayTxnId = "MOMO-SUCCESS-TXN-001";

        Booking booking;
        PaymentAttempt transaction;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));
            booking = Booking.Create(
                customerId,
                "Customer Test",
                "customer@example.com",
                showTime.MovieId,
                "Movie Test",
                showTime.CinemaId,
                "Cinema Test",
                showTime.ScreenId,
                "SCREEN-01",
                ScreenType.TwoD,
                showTime.Id,
                showTime.ShowDate,
                showTime.StartAt);
            ReserveSeatForBooking(seatEntity, booking);
            booking.AddTicket(seatEntity);
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();

            transaction = booking.AddPaymentAttempt(
                PaymentMethod.Momo,
                DateTimeOffset.UtcNow.AddMinutes(15));
            booking.InitializePaymentAttempt(
                transaction.Id,
                gatewayTxnId,
                "https://momo.example/payment");
            await db.SaveChangesAsync();
        }

        _factory.PaymentServiceMock
            .Setup(payment => payment.ConfirmPaymentAsync(
                It.IsAny<ConfirmPaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: true,
                BookingId: booking.Id,
                GatewayTransactionId: gatewayTxnId,
                Amount: booking.TotalPrice));

        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/payments/momo-ipn",
            new
            {
                orderId = gatewayTxnId,
                amount = booking.TotalPrice.ToString("0"),
                resultCode = 0,
                signature = "verified-by-test-gateway"
            });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await verifyDb.PaymentAttempts.FirstAsync(attempt => attempt.Id == transaction.Id))
            .Status.Should().Be(PaymentAttemptStatus.Success);
        (await verifyDb.Bookings.FirstAsync(item => item.Id == booking.Id))
            .BookingStatus.Should().Be(BookingStatus.Confirmed);
        var soldSeat = await verifyDb.ShowTimeSeats.FirstAsync(item => item.Id == seat.Id);
        soldSeat.Status.Should().Be(ShowTimeSeatStatus.Sold);
        soldSeat.BookingId.Should().Be(booking.Id);
    }

    [Fact]
    public async Task VnpayIpn_WhenVerifiedAmountDoesNotMatchAttempt_ShouldNotConfirmBooking()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();
        const string gatewayTxnId = "VNPAY-AMOUNT-MISMATCH-TXN";

        Booking booking;
        PaymentAttempt transaction;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(item => item.Id == seat.Id);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));
            booking = Booking.Create(
                customerId,
                "Customer Test",
                "customer@example.com",
                showTime.MovieId,
                "Movie Test",
                showTime.CinemaId,
                "Cinema Test",
                showTime.ScreenId,
                "SCREEN-01",
                ScreenType.TwoD,
                showTime.Id,
                showTime.ShowDate,
                showTime.StartAt);
            ReserveSeatForBooking(seatEntity, booking);
            booking.AddTicket(seatEntity);
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();

            transaction = booking.AddPaymentAttempt(
                PaymentMethod.VnPay,
                DateTimeOffset.UtcNow.AddMinutes(15));
            booking.InitializePaymentAttempt(
                transaction.Id,
                gatewayTxnId,
                "https://sandbox.vnpayment.vn");
            await db.SaveChangesAsync();
        }

        _factory.PaymentServiceMock
            .Setup(payment => payment.ConfirmPaymentAsync(
                It.IsAny<ConfirmPaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: true,
                BookingId: booking.Id,
                GatewayTransactionId: gatewayTxnId,
                Amount: booking.TotalPrice - 1m));

        var response = await _factory.CreateClient().GetAsync(
            $"/api/payments/vnpay-ipn?vnp_TxnRef={gatewayTxnId}&vnp_ResponseCode=00&vnp_TransactionStatus=00");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
        {
            document.RootElement.GetProperty("rspCode").GetString().Should().Be("02");
        }

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var updatedTransaction = await verifyDb.PaymentAttempts
            .FirstAsync(attempt => attempt.Id == transaction.Id);
        updatedTransaction.Status.Should().Be(PaymentAttemptStatus.Failed);
        updatedTransaction.FailureReason.Should().Contain("amount does not match");
        (await verifyDb.Bookings.FirstAsync(item => item.Id == booking.Id))
            .BookingStatus.Should().Be(BookingStatus.Pending);
        var lockedSeat = await verifyDb.ShowTimeSeats.FirstAsync(item => item.Id == seat.Id);
        lockedSeat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        lockedSeat.LockedBy.Should().Be(customerId);
    }

    [Fact]
    public async Task VnpayIpn_WhenReservationBelongsToAnotherBooking_ShouldNotSellSeat()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seededSeat) = await _factory.SeedShowTimeWithSeatsAsync();
        const string gatewayTxnId = "VNPAY-STALE-RESERVATION-TXN";
        var firstUserId = Guid.NewGuid();
        var secondUserId = Guid.NewGuid();
        Booking firstBooking;
        Booking secondBooking;
        PaymentAttempt firstAttempt;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seat = await db.ShowTimeSeats.FirstAsync(item => item.Id == seededSeat.Id);
            var now = DateTimeOffset.UtcNow;

            firstBooking = Booking.Create(
                firstUserId, "First Customer", "first@example.com",
                showTime.MovieId, "Movie Test",
                showTime.CinemaId, "Cinema Test",
                showTime.ScreenId, "SCREEN-01", ScreenType.TwoD,
                showTime.Id, showTime.ShowDate, showTime.StartAt);
            seat.Lock(firstUserId, now.AddMinutes(10));
            ReserveSeatForBooking(seat, firstBooking);
            firstBooking.AddTicket(seat);

            seat.TryReleaseIfReservedBy(firstUserId, firstBooking.Id).Should().BeTrue();
            seat.Lock(secondUserId, DateTimeOffset.UtcNow.AddMinutes(10));
            secondBooking = Booking.Create(
                secondUserId, "Second Customer", "second@example.com",
                showTime.MovieId, "Movie Test",
                showTime.CinemaId, "Cinema Test",
                showTime.ScreenId, "SCREEN-01", ScreenType.TwoD,
                showTime.Id, showTime.ShowDate, showTime.StartAt);
            ReserveSeatForBooking(seat, secondBooking);
            secondBooking.AddTicket(seat);

            firstAttempt = firstBooking.AddPaymentAttempt(
                PaymentMethod.VnPay,
                now.AddMinutes(10),
                now);
            firstBooking.InitializePaymentAttempt(
                firstAttempt.Id,
                gatewayTxnId,
                "https://sandbox.vnpayment.vn");
            db.Bookings.AddRange(firstBooking, secondBooking);
            await db.SaveChangesAsync();
        }

        _factory.PaymentServiceMock
            .Setup(payment => payment.ConfirmPaymentAsync(
                It.IsAny<ConfirmPaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: true,
                BookingId: firstBooking.Id,
                GatewayTransactionId: gatewayTxnId,
                Amount: firstBooking.TotalPrice));

        var response = await _factory.CreateClient().GetAsync(
            $"/api/payments/vnpay-ipn?vnp_TxnRef={gatewayTxnId}&vnp_ResponseCode=00&vnp_TransactionStatus=00");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await verifyDb.PaymentAttempts.FirstAsync(attempt => attempt.Id == firstAttempt.Id))
            .Status.Should().Be(PaymentAttemptStatus.Failed);
        (await verifyDb.Bookings.FirstAsync(booking => booking.Id == firstBooking.Id))
            .BookingStatus.Should().Be(BookingStatus.Expired);
        var stillReservedSeat = await verifyDb.ShowTimeSeats
            .FirstAsync(item => item.Id == seededSeat.Id);
        stillReservedSeat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        stillReservedSeat.LockedBy.Should().Be(secondUserId);
        stillReservedSeat.BookingId.Should().Be(secondBooking.Id);
    }

    [Fact]
    public async Task Database_ShouldAllowOnlyOnePendingPaymentAttemptPerBooking()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var now = DateTimeOffset.UtcNow;
        var customerId = Guid.NewGuid();
        var booking = Booking.Create(
            customerId,
            "Customer Test",
            "customer@example.com",
            showTime.MovieId,
            "Movie Test",
            showTime.CinemaId,
            "Cinema Test",
            showTime.ScreenId,
            "SCREEN-01",
            ScreenType.TwoD,
            showTime.Id,
            showTime.ShowDate,
            showTime.StartAt);
        seat.Lock(customerId, now.AddMinutes(15));
        ReserveSeatForBooking(seat, booking);
        booking.AddTicket(seat);
        var firstAttempt = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            now.AddMinutes(15),
            now);
        booking.MarkPaymentAttemptFailed(firstAttempt.Id, "Initial failure");

        using (var seedScope = _factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
        }

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();
        var firstDb = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var firstBooking = await firstDb.Bookings
            .Include(x => x.PaymentAttempts)
            .SingleAsync(x => x.Id == booking.Id);
        var secondBooking = await secondDb.Bookings
            .Include(x => x.PaymentAttempts)
            .SingleAsync(x => x.Id == booking.Id);

        firstBooking.AddPaymentAttempt(PaymentMethod.VnPay, now.AddMinutes(20), now);
        secondBooking.AddPaymentAttempt(PaymentMethod.Momo, now.AddMinutes(20), now);

        await firstDb.SaveChangesAsync();
        var act = () => secondDb.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();

        var pendingAttempts = await firstDb.PaymentAttempts
            .CountAsync(x => x.BookingId == booking.Id && x.Status == PaymentAttemptStatus.Pending);
        pendingAttempts.Should().Be(1);
    }

    [Fact]
    public async Task VnpayIpn_WithInvalidSignature_ShouldNotChangePaymentBookingOrSeat()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();
        const string gatewayTxnId = "VNPAY-INVALID-SIGNATURE-TXN";

        PaymentAttempt transaction;
        Booking booking;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));

            booking = Booking.Create(
                customerId, "Customer Test", "customer@example.com",
                showTime.MovieId, "Movie Test",
                showTime.CinemaId, "Cinema Test",
                showTime.ScreenId, "SCREEN-01", ScreenType.TwoD,
                showTime.Id, showTime.ShowDate, showTime.StartAt);
            ReserveSeatForBooking(seatEntity, booking);
            booking.AddTicket(seatEntity);
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();

            transaction = booking.AddPaymentAttempt(
                PaymentMethod.VnPay,
                DateTimeOffset.UtcNow.AddMinutes(15));
            booking.InitializePaymentAttempt(
                transaction.Id,
                gatewayTxnId,
                "https://sandbox.vnpayment.vn");
            await db.SaveChangesAsync();
        }

        _factory.PaymentServiceMock
            .Setup(p => p.ConfirmPaymentAsync(
                It.IsAny<ConfirmPaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConfirmPaymentResult(
                IsVerified: false,
                IsSuccess: false,
                BookingId: booking.Id,
                GatewayTransactionId: gatewayTxnId,
                ErrorMessage: "Invalid payment signature."));

        var client = _factory.CreateClient();
        var response = await client.GetAsync(
            $"/api/payments/vnpay-ipn?vnp_TxnRef={gatewayTxnId}&vnp_ResponseCode=00&vnp_SecureHash=invalid");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
        {
            doc.RootElement.GetProperty("rspCode").GetString().Should().Be("97");
        }

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await verifyDb.PaymentAttempts.FirstAsync(t => t.Id == transaction.Id))
            .Status.Should().Be(PaymentAttemptStatus.Pending);
        (await verifyDb.Bookings.FirstAsync(b => b.Id == booking.Id))
            .BookingStatus.Should().Be(BookingStatus.Pending);
        var unchangedSeat = await verifyDb.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        unchangedSeat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        unchangedSeat.LockedBy.Should().Be(customerId);
    }

    [Fact]
    public async Task CreateBooking_VnpayCallbackAndCheckIn_ShouldCompleteBookingLifecycle()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();
        var customerEmail = $"e2e-{customerId:N}@example.com";
        const string gatewayTxnId = "VNPAY-END-TO-END-TXN";

        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                Id = customerId,
                UserName = customerEmail,
                Email = customerEmail,
                FullName = "E2E Customer"
            };

            var createUserResult = await userManager.CreateAsync(user, "E2e-test-123!");
            createUserResult.Succeeded.Should().BeTrue(
                string.Join("; ", createUserResult.Errors.Select(error => error.Description)));

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));
            await db.SaveChangesAsync();
        }

        _factory.PaymentServiceMock
            .Setup(p => p.CreatePaymentAsync(
                It.IsAny<CreatePaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreatePaymentResult(
                Success: true,
                PaymentUrl: "https://sandbox.vnpayment.vn/payment",
                GatewayTransactionId: gatewayTxnId,
                RedirectBehavior: PaymentRedirectBehavior.Redirect));

        _factory.PaymentServiceMock
            .Setup(p => p.ConfirmPaymentAsync(
                It.IsAny<ConfirmPaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfirmPaymentRequest request, CancellationToken _) =>
                new ConfirmPaymentResult(
                    IsVerified: true,
                    IsSuccess: true,
                    BookingId: request.BookingId,
                    GatewayTransactionId: gatewayTxnId,
                    ErrorMessage: null,
                    Amount: seat.Price));

        var customerClient = _factory.CreateClientWithAuth(customerId);
        var createStartedAt = DateTimeOffset.UtcNow;
        var createResponse = await customerClient.PostAsJsonAsync(
            "/api/bookings",
            new CreateBookingDto(
                showTime.Id,
                [seat.Id],
                [],
                "VnPay"));
        var createCompletedAt = DateTimeOffset.UtcNow;

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        createResponse.Headers.Location.Should().NotBeNull();

        var duplicateBookingResponse = await customerClient.PostAsJsonAsync(
            "/api/bookings",
            new CreateBookingDto(showTime.Id, [seat.Id], [], "VnPay"));
        duplicateBookingResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        Guid bookingId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            bookingId = await db.Bookings
                .Where(b => b.UserId == customerId)
                .Select(b => b.Id)
                .SingleAsync();
            (await db.ShowTimeSeats
                .Where(s => s.Id == seat.Id)
                .Select(s => s.BookingId)
                .SingleAsync())
                .Should()
                .Be(bookingId);

            var paymentExpiresAt = await db.Bookings
                .Where(b => b.Id == bookingId)
                .Select(b => b.PaymentDeadlineAt)
                .SingleAsync();
            paymentExpiresAt.Should().NotBeNull();
            var paymentSeatHoldUntil = await db.ShowTimeSeats
                .Where(s => s.Id == seat.Id)
                .Select(s => s.LockedUntil)
                .SingleAsync();

            paymentExpiresAt!.Value.Should().BeOnOrAfter(
                createStartedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentExpirationMinutes).AddSeconds(-1));
            paymentExpiresAt.Value.Should().BeBefore(
                createCompletedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentExpirationMinutes).AddSeconds(1));
            paymentSeatHoldUntil.Should().NotBeNull();
            paymentSeatHoldUntil!.Value.Should().BeOnOrAfter(
                createStartedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentSeatHoldMinutes).AddSeconds(-1));
            paymentSeatHoldUntil.Value.Should().BeBefore(
                createCompletedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentSeatHoldMinutes).AddSeconds(1));
        }

        var showTimeDetails = await customerClient.GetFromJsonAsync<JsonElement>(
            $"/api/showtimes/{showTime.Id}");
        showTimeDetails.GetProperty("seats")
            .EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == seat.Id)
            .GetProperty("bookingId")
            .GetGuid()
            .Should()
            .Be(bookingId);

        var callbackResponse = await customerClient.GetAsync(
            $"/api/payments/vnpay-ipn?vnp_TxnRef={gatewayTxnId}&vnp_ResponseCode=00&vnp_TransactionStatus=00");
        callbackResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        Guid transactionId;
        string checkInCode;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = await db.Bookings.FirstAsync(b => b.Id == bookingId);
            booking.BookingStatus.Should().Be(BookingStatus.Confirmed);
            booking.CheckInCode.Should().NotBeNullOrWhiteSpace();
            checkInCode = booking.CheckInCode!;
            transactionId = await db.PaymentAttempts
                .Where(t => t.BookingId == bookingId)
                .Select(t => t.Id)
                .SingleAsync();
        }

        var adminClient = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "e2e-admin@example.com",
            roles: ["Admin"],
            permissions: [PermissionNames.BookingsManage]);
        var checkInResponse = await adminClient.PostAsJsonAsync(
            "/api/admin/bookings/check-in",
            new CheckInBookingDto { Code = checkInCode });

        checkInResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await verifyDb.Bookings.FirstAsync(b => b.Id == bookingId))
            .BookingStatus.Should().Be(BookingStatus.CheckedIn);
        (await verifyDb.PaymentAttempts.FirstAsync(t => t.Id == transactionId))
            .Status.Should().Be(PaymentAttemptStatus.Success);
        var soldSeat = await verifyDb.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        soldSeat.Status.Should().Be(ShowTimeSeatStatus.Sold);
        soldSeat.BookingId.Should().Be(bookingId);
    }

    [Fact]
    public async Task RetryPayment_ShouldUseConfiguredSeatAndPaymentExpirations()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();
        var customerEmail = $"retry-{customerId:N}@example.com";

        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                Id = customerId,
                UserName = customerEmail,
                Email = customerEmail,
                FullName = "Retry Customer"
            };
            (await userManager.CreateAsync(user, "Retry-test-123!")).Succeeded.Should().BeTrue();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));
            await db.SaveChangesAsync();
        }

        _factory.PaymentServiceMock
            .Setup(p => p.CreatePaymentAsync(
                It.IsAny<CreatePaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CreatePaymentRequest request, CancellationToken _) =>
                new CreatePaymentResult(
                    Success: true,
                    PaymentUrl: "https://sandbox.vnpayment.vn/payment",
                    GatewayTransactionId: $"retry-{request.PaymentAttemptId:N}",
                    RedirectBehavior: PaymentRedirectBehavior.Redirect));

        var client = _factory.CreateClientWithAuth(customerId);
        var createResponse = await client.PostAsJsonAsync(
            "/api/bookings",
            new CreateBookingDto(
                showTime.Id,
                [seat.Id],
                [],
                "VnPay"));
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        Guid bookingId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = await db.Bookings
                .Include(b => b.PaymentAttempts)
                .SingleAsync(b => b.UserId == customerId);
            bookingId = booking.Id;

            var initialAttempt = booking.GetPendingPaymentAttempt();
            initialAttempt.Should().NotBeNull();
            booking.MarkPaymentAttemptFailed(
                initialAttempt!.Id,
                "Previous attempt failed.");
            await db.SaveChangesAsync();
        }

        var retryStartedAt = DateTimeOffset.UtcNow;
        var retryResponse = await client.PostAsJsonAsync(
            $"/api/bookings/{bookingId}/retry-payment",
            new RetryPaymentDto("VnPay"));
        var retryCompletedAt = DateTimeOffset.UtcNow;

        retryResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var transactions = await verifyDb.PaymentAttempts
            .Where(t => t.BookingId == bookingId)
            .ToListAsync();
        transactions.Should().HaveCount(2);
        transactions.Should().ContainSingle(x => x.Status == PaymentAttemptStatus.Failed);
        var pendingTransaction = transactions.Should()
            .ContainSingle(x => x.Status == PaymentAttemptStatus.Pending)
            .Which;
        var paymentDeadline = await verifyDb.Bookings
            .Where(b => b.Id == bookingId)
            .Select(b => b.PaymentDeadlineAt)
            .SingleAsync();
        paymentDeadline.Should().NotBeNull();
        paymentDeadline!.Value.Should().BeOnOrAfter(
            retryStartedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentExpirationMinutes).AddSeconds(-1));
        paymentDeadline.Value.Should().BeBefore(
            retryCompletedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentExpirationMinutes).AddSeconds(1));

        var updatedSeat = await verifyDb.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        updatedSeat.LockedUntil.Should().NotBeNull();
        updatedSeat.LockedUntil!.Value.Should().BeOnOrAfter(
            retryStartedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentSeatHoldMinutes).AddSeconds(-1));
        updatedSeat.LockedUntil.Value.Should().BeBefore(
            retryCompletedAt.AddMinutes(CustomWebApplicationFactory.TestPaymentSeatHoldMinutes).AddSeconds(1));
    }

    [Fact]
    public async Task VnpayIpn_WhenPaymentFails_ShouldKeepBookingAndSeatsForRetry()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();

        var customerId = Guid.NewGuid();
        var client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));

        var booking = Booking.Create(
            customerId, "Customer Test", "customer@example.com",
            showTime.MovieId, "Movie Test",
            showTime.CinemaId, "Cinema Test",
            showTime.ScreenId, "SCREEN-01", ScreenType.TwoD,
            showTime.Id, showTime.ShowDate, showTime.StartAt);

        ReserveSeatForBooking(seatEntity, booking);
        booking.AddTicket(seatEntity);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        const string gatewayTxnId = "VNPAY-FAILED-TXN-999";
        var transaction = booking.AddPaymentAttempt(
            PaymentMethod.VnPay,
            DateTimeOffset.UtcNow.AddMinutes(15));
        booking.InitializePaymentAttempt(
            transaction.Id,
            gatewayTxnId,
            "https://sandbox.vnpayment.vn");
        await db.SaveChangesAsync();

        // Mock gateway confirmation failure (e.g. user cancelled or card error)
        _factory.PaymentServiceMock
            .Setup(p => p.ConfirmPaymentAsync(It.IsAny<ConfirmPaymentRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConfirmPaymentResult(
                IsVerified: true,
                IsSuccess: false,
                BookingId: booking.Id,
                GatewayTransactionId: gatewayTxnId,
                ErrorMessage: "Payment declined by issuing bank."));

        // Act: Call VNPay IPN with failure code
        var ipnUrl = $"/api/payments/vnpay-ipn?vnp_TxnRef={gatewayTxnId}&vnp_ResponseCode=99&vnp_TransactionStatus=02";
        var response = await client.GetAsync(ipnUrl);

        // Assert HTTP response
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Assert Database State
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var updatedTxn = await verifyDb.PaymentAttempts.FirstAsync(t => t.Id == transaction.Id);
        updatedTxn.Status.Should().Be(PaymentAttemptStatus.Failed);
        updatedTxn.FailureReason.Should().Be("Payment declined by issuing bank.");

        var updatedBooking = await verifyDb.Bookings.FirstAsync(b => b.Id == booking.Id);
        updatedBooking.BookingStatus.Should().Be(BookingStatus.Pending);
        updatedBooking.PaymentDeadlineAt.Should().BeAfter(DateTimeOffset.UtcNow);

        // Seats remain locked during the bounded retry window.
        var updatedSeat = await verifyDb.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        updatedSeat.Status.Should().Be(ShowTimeSeatStatus.Locked);
        updatedSeat.LockedBy.Should().Be(customerId);

        var ownerClient = _factory.CreateClientWithAuth(customerId);
        var paymentResult = await ownerClient.GetFromJsonAsync<JsonElement>(
            $"/api/payments/result?txnRef={gatewayTxnId}");
        paymentResult.GetProperty("canRetry").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task BookingAndPaymentDetails_ShouldOnlyBeVisibleToBookingOwner()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();
        const string gatewayTxnId = "BOOKING-OWNER-TEST-TXN";

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
            var booking = Booking.Create(
                customerId,
                "Customer Test",
                "customer@example.com",
                showTime.MovieId,
                "Movie Test",
                showTime.CinemaId,
                "Cinema Test",
                showTime.ScreenId,
                "SCREEN-01",
                ScreenType.TwoD,
                showTime.Id,
                showTime.ShowDate,
                showTime.StartAt);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));
            ReserveSeatForBooking(seatEntity, booking);
            booking.AddTicket(seatEntity);
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();

            var transaction = booking.AddPaymentAttempt(
                PaymentMethod.VnPay,
                DateTimeOffset.UtcNow.AddMinutes(15));
            booking.InitializePaymentAttempt(
                transaction.Id,
                gatewayTxnId,
                "https://sandbox.vnpayment.vn");
            await db.SaveChangesAsync();
        }

        var ownerClient = _factory.CreateClientWithAuth(customerId);
        var otherCustomerClient = _factory.CreateClientWithAuth(Guid.NewGuid());

        var foreignBookingResponse = await otherCustomerClient.GetAsync(
            $"/api/bookings/{(await GetBookingIdAsync(gatewayTxnId))}");
        var foreignPaymentResponse = await otherCustomerClient.GetAsync(
            $"/api/payments/result?txnRef={gatewayTxnId}");
        var ownerBookingResponse = await ownerClient.GetAsync(
            $"/api/bookings/{(await GetBookingIdAsync(gatewayTxnId))}");
        var ownerPaymentResponse = await ownerClient.GetAsync(
            $"/api/payments/result?txnRef={gatewayTxnId}");

        foreignBookingResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignPaymentResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        ownerBookingResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        ownerPaymentResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminCancelPendingBooking_ShouldCancelPaymentAndReleaseSeats()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();

        Guid bookingId;
        Guid transactionId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatEntity = await db.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
            seatEntity.Lock(customerId, DateTimeOffset.UtcNow.AddMinutes(15));

            var booking = Booking.Create(
                customerId,
                "Customer Test",
                "customer@example.com",
                showTime.MovieId,
                "Movie Test",
                showTime.CinemaId,
                "Cinema Test",
                showTime.ScreenId,
                "SCREEN-01",
                ScreenType.TwoD,
                showTime.Id,
                showTime.ShowDate,
                showTime.StartAt);
            ReserveSeatForBooking(seatEntity, booking);
            booking.AddTicket(seatEntity);
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
            bookingId = booking.Id;

            var transaction = booking.AddPaymentAttempt(
                PaymentMethod.VnPay,
                DateTimeOffset.UtcNow.AddMinutes(15));
            booking.InitializePaymentAttempt(
                transaction.Id,
                "ADMIN-CANCEL-TEST-TXN",
                "https://sandbox.vnpayment.vn");
            await db.SaveChangesAsync();
            transactionId = transaction.Id;
        }

        var adminClient = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "admin@example.com",
            roles: ["Admin"],
            permissions: [PermissionNames.BookingsManage]);
        var response = await adminClient.PutAsync(
            $"/api/admin/bookings/{bookingId}/cancel",
            content: null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await verifyDb.Bookings.FirstAsync(b => b.Id == bookingId))
            .BookingStatus.Should().Be(BookingStatus.Cancelled);
        (await verifyDb.PaymentAttempts.FirstAsync(t => t.Id == transactionId))
            .Status.Should().Be(PaymentAttemptStatus.Cancelled);
        var releasedSeat = await verifyDb.ShowTimeSeats.FirstAsync(s => s.Id == seat.Id);
        releasedSeat.Status.Should().Be(ShowTimeSeatStatus.Available);
        releasedSeat.LockedBy.Should().BeNull();
    }

    [Fact]
    public async Task CustomerBookingHistory_WhenDateIsSpecified_ShouldOnlyReturnBookingsForThatDate()
    {
        await _factory.ResetDatabaseAsync();
        var (showTime, _) = await _factory.SeedShowTimeWithSeatsAsync();
        var customerId = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Bookings.AddRange(
                Booking.Create(
                    customerId,
                    "Customer Test",
                    "customer@example.com",
                    showTime.MovieId,
                    "Movie Test",
                    showTime.CinemaId,
                    "Cinema Test",
                    showTime.ScreenId,
                    "SCREEN-01",
                    ScreenType.TwoD,
                    showTime.Id,
                    showTime.ShowDate,
                    showTime.StartAt),
                Booking.Create(
                    customerId,
                    "Customer Test",
                    "customer@example.com",
                    showTime.MovieId,
                    "Movie Test",
                    showTime.CinemaId,
                    "Cinema Test",
                    showTime.ScreenId,
                    "SCREEN-01",
                    ScreenType.TwoD,
                    showTime.Id,
                    showTime.ShowDate.AddDays(1),
                    showTime.StartAt.AddDays(1)));
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClientWithAuth(customerId);
        var response = await client.GetAsync(
            $"/api/bookings/history?pageNumber=1&pageSize=10&date={showTime.ShowDate:yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = document.RootElement.GetProperty("items");
        items.GetArrayLength().Should().Be(1);
        items[0].GetProperty("showTimeDate").GetString()
            .Should().Be(showTime.ShowDate.ToString("yyyy-MM-dd"));
    }

    private async Task<Guid> GetBookingIdAsync(string gatewayTxnId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.PaymentAttempts
            .Where(transaction => transaction.GatewayTransactionId == gatewayTxnId)
            .Select(transaction => transaction.BookingId)
            .SingleAsync();
    }

    private static void ReserveSeatForBooking(ShowTimeSeat seat, Booking booking)
    {
        var now = DateTimeOffset.UtcNow;
        seat.ExtendLock(
            booking.UserId,
            booking.Id,
            now,
            now.AddMinutes(16));
    }
}
