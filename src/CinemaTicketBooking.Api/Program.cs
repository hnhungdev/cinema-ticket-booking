using CinemaTicketBooking.Application;
using CinemaTicketBooking.Infrastructure;
using CinemaTicketBooking.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplicationServices()
    .AddInfrastructureServices(builder.Configuration, builder.Environment)
    .AddApiServices(builder.Configuration);

var app = builder.Build();

app.UseApi();
await app.UseInfrastructureAsync();

await app.RunAsync();

public partial class Program { }
