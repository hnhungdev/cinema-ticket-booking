using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CinemaTicketBooking.Application.Abstractions;
using CinemaTicketBooking.Api.BackgroundJobs;
using CinemaTicketBooking.Api.ExceptionHandlers;
using CinemaTicketBooking.Api.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace CinemaTicketBooking.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration cfg)
    {
        services.AddCarter();

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter());
        });

        services.AddHttpContextAccessor();

        services.AddExceptionHandler<CustomExceptionHandler>();

        services.AddEndpointsApiExplorer();

        // =====================================================
        // Swagger
        // =====================================================

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Cinema Ticket Booking API",
                Version = "v1",
                Description = "API for Cinema Ticket Booking System"
            });

            options.AddSecurityDefinition("Bearer",
                new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    Description = "Bearer {access_token}"
                });

            options.AddSecurityRequirement(
                new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
        });

        // =====================================================
        // Authentication
        // =====================================================

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    ValidIssuer = cfg["Jwt:Issuer"],
                    ValidAudience = cfg["Jwt:Audience"],

                    IssuerSigningKey = new SymmetricSecurityKey(
                        Convert.FromBase64String(cfg["Jwt:Key"]!)),

                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {

                    OnMessageReceived = context =>
                    {
                        var accessToken =
                            context.Request.Query["access_token"];

                        if (!string.IsNullOrWhiteSpace(accessToken) &&
                            context.HttpContext.Request.Path.StartsWithSegments("/hubs/tickets"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });


        // =====================================================
        // Authorization
        // =====================================================

        services.AddAuthorization(options =>
        {
            foreach (var permission in PermissionSeeder.All.Keys)
            {
                options.AddPolicy(permission, policy =>
                {
                    policy.RequireClaim(
                        CustomClaimTypes.Permission,
                        permission);
                });
            }
        });

        // =======================================================
        // Rate Limit
        // =======================================================
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Policy "sliding" - 10 requests / 10s / 1 IP (for sensitive endpoints)
            options.AddSlidingWindowLimiter("sliding", opt =>
            {
                opt.PermitLimit = 10;
                opt.Window = TimeSpan.FromSeconds(10);
                opt.SegmentsPerWindow = 2;
                opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                opt.QueueLimit = 2;
            });

            // Global limiter — apply default for all requests based on IP
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 5
                    }));
        });

        // =====================================================
        // CORS
        // =====================================================

        var allowedOrigins =
            cfg.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options =>
        {
            options.AddPolicy("AllowFrontendOrigins", builder =>
            {
                builder
                    .WithOrigins(
                        allowedOrigins
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Distinct()
                            .ToArray())
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
            });
        });

        // =====================================================
        // SignalR
        // =====================================================

        services.AddScoped<
            IShowTimeSeatRealtimePublisher,
            ShowTimeSeatRealtimePublisher>();

        services.AddSignalR()
            .AddJsonProtocol(options =>
            {
                options.PayloadSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });

        // Background jobs
        services.AddHostedService<ExpirePendingBookingsBackgroundJob>();
        services.AddHostedService<ReleaseExpiredSeatsBackgroundJob>();

        return services;
    }
    public static WebApplication UseApi(this WebApplication app)
    {
        app.UseExceptionHandler(_ => { });

        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
        });

        app.UseRouting();

        app.UseRateLimiter();

        app.UseCors("AllowFrontendOrigins");

        app.UseAuthentication();

        app.UseAuthorization();

        app.MapHub<ShowTimeSeatStatusHub>("/hubs/tickets");

        app.MapCarter();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint(
                    "/swagger/v1/swagger.json",
                    "Cinema Ticket Booking API v1");

                options.RoutePrefix = "api";
            });
        }

        return app;
    }
}