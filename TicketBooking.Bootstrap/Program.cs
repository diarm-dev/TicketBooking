using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TicketBooking.Adapters.Infrastructure.Logging;
using TicketBooking.Adapters.Infrastructure.Notifications;
using TicketBooking.Adapters.Infrastructure.Payments.Creators;
using TicketBooking.Adapters.Infrastructure.Payments.Factories;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Adapters.Persistence.Repositories;
using TicketBooking.Adapters.Rest.Controllers;
using TicketBooking.Adapters.Rest.ExceptionHandling;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Discounts;
using TicketBooking.Domain.Policies.Factories;
using TicketBooking.Domain.Services;

var builder = WebApplication.CreateBuilder(args);

// REST adapter
builder.Services.AddControllers()
    .AddApplicationPart(typeof(BookingsController).Assembly)
    .AddJsonOptions(o =>
    {
        // enum-et si tekst ("Concert") jo si numra
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Domain
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IBookingService, BookingService>();

builder.Services.AddSingleton<IEventPolicyFactory, ConcertPolicyFactory>();
builder.Services.AddSingleton<IEventPolicyFactory, ConferencePolicyFactory>();
builder.Services.AddSingleton<IEventPolicyFactory, MatchPolicyFactory>();

builder.Services.AddSingleton<IDiscountStrategy, EarlyBirdDiscountStrategy>();
builder.Services.AddSingleton<IDiscountStrategy, StudentDiscountStrategy>();
builder.Services.AddSingleton<IDiscountStrategy, GroupDiscountStrategy>();
builder.Services.AddSingleton<IDiscountStrategy, NoDiscountStrategy>();

// Persistence adapter
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Infrastructure adapter
builder.Services.AddSingleton<PaymentGatewayCreator, CardGatewayCreator>();
builder.Services.AddSingleton<PaymentGatewayCreator, PayPalGatewayCreator>();
builder.Services.AddSingleton<PaymentGatewayCreator, CashGatewayCreator>();
builder.Services.AddSingleton<IPaymentGatewayFactory, PaymentGatewayFactory>();
builder.Services.AddSingleton<INotificationSender, ConsoleNotificationSender>();
builder.Services.AddSingleton<IAuditLog, FileAuditLog>();

var app = builder.Build();

// Krijon databazën nëse nuk ekziston (pa migrations)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseExceptionHandler(_ => { });
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();

// Duhet për testet (WebApplicationFactory)
public partial class Program { }
