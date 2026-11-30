using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore.Diagnostics;
using CinemaTicketBooking.Infrastructure.Persistence;
using CinemaTicketBooking.Infrastructure.Persistence.Interceptors;
using CinemaTicketBooking.Infrastructure.Persistence.Extensions;
using CinemaTicketBooking.Application.Abstractions;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Infrastructure.Payments.Momo;
using CinemaTicketBooking.Infrastructure.Payments.Vnpay;
using CinemaTicketBooking.Infrastructure.FileStorages;
using Minio;
using Microsoft.Extensions.Options;
using CinemaTicketBooking.Infrastructure.Notifications;
using StackExchange.Redis;
using CinemaTicketBooking.Application.Abstractions.Notifications;
using CinemaTicketBooking.Infrastructure.Persistence.Identity;
using CinemaTicketBooking.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Identity;
using CinemaTicketBooking.Infrastructure.Otp;
using CinemaTicketBooking.Infrastructure.Persistence.Options;
using CinemaTicketBooking.Application.Common.Options;
using CinemaTicketBooking.Infrastructure.Payments.Mock;
using Microsoft.Extensions.Hosting;

namespace CinemaTicketBooking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration cfg,
        IHostEnvironment environment)
    {
        services.Scan(s => s
            .FromAssemblyOf<InfrastructureMarker>()
            .AddClasses(c => c.Where(t => t.Name.EndsWith("Service")))
            .UsingRegistrationStrategy(Scrutor.RegistrationStrategy.Skip)
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.Scan(s => s
            .FromAssemblyOf<InfrastructureMarker>()
            .AddClasses(c => c.Where(t => t.Name.EndsWith("Repository")))
            .UsingRegistrationStrategy(Scrutor.RegistrationStrategy.Skip)
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.Configure<OtpOptions>(cfg.GetSection("Otp"));

        services.AddOptions<BookingTimingOptions>()
            .Bind(cfg.GetSection(BookingTimingOptions.SectionName))
            .Validate(options =>
                    options.SeatSelectionHoldMinutes > 0 &&
                    options.PaymentSeatHoldMinutes > 0 &&
                    options.PaymentExpirationMinutes > 0,
                "Booking timing values must be greater than zero.")
            .Validate(options =>
                    options.PaymentSeatHoldMinutes > options.PaymentExpirationMinutes,
                "Payment seat hold must be longer than the payment expiration.")
            .ValidateOnStart();
        services.AddSingleton(sp =>
            sp.GetRequiredService<IOptions<BookingTimingOptions>>().Value);

        services.Configure<RedisOptions>(cfg.GetSection("Redis"));

        services.AddSingleton<IConnectionMultiplexer>(sp =>
       {
           var redisOptions = sp
               .GetRequiredService<IOptions<RedisOptions>>()
               .Value;

           var options = ConfigurationOptions.Parse(redisOptions.EndPoint);

           options.Password = redisOptions.Password;

           options.AbortOnConnectFail = false;

           options.ConnectRetry = 3;

           options.ConnectTimeout = 5000;

           options.SyncTimeout = 5000;

           return ConnectionMultiplexer.Connect(options);
       });


        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        services.AddScoped<ISaveChangesInterceptor, DispatchDomainEventsInterceptor>();

        services.AddScoped<IUnitOfWork, EFUnitOfWork>();

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseSqlServer(cfg.GetConnectionString("DefaultConnection"));
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
        });

        services.Configure<JwtOptions>(cfg.GetSection("Jwt"));
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.Configure<EmailOptions>(
            cfg.GetSection(EmailOptions.SectionName));
        services.AddScoped<INotificationSender, EmailNotificationSender>();

        services.Configure<MomoOptions>(cfg.GetSection(MomoOptions.SectionName));

        services.Configure<VnpayOptions>(cfg.GetSection(VnpayOptions.SectionName));

        if (environment.IsDevelopment())
        {
            services.AddScoped<IPaymentService, MockPaymentGateway>();
        }

        services.AddScoped<IPaymentServiceFactory, PaymentServiceFactory>();

        services.AddScoped<ICurrentRequestContext, CurrentRequestContext>();

        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddHttpContextAccessor();

        // File storage (MinIO)
        services.Configure<MinioOptions>(
            cfg.GetSection(MinioOptions.SectionName));

        var minioOpts = cfg
            .GetSection(MinioOptions.SectionName)
            .Get<MinioOptions>()
            ?? throw new InvalidOperationException("MinIO configuration is missing.");

        // Register MinIO client
        services.AddSingleton<IMinioClient>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<MinioOptions>>().Value;

            var client = new MinioClient()
                .WithEndpoint(opts.Endpoint)
                .WithCredentials(
                    opts.AccessKey,
                    opts.SecretKey);

            if (opts.UseSsl)
            {
                client = client.WithSSL();
            }

            return client.Build();
        });

        services.AddHttpClient();

        // File storage service
        services.AddScoped<IFileStorageService, MinioFileStorageService>();

        return services;
    }

    public static async Task<WebApplication> UseInfrastructureAsync(this WebApplication app)
    {
        await app.InitialiseDatabaseAsync();
        return app;
    }
}
