using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TicketBooking.Bootstrap.Data;
using TicketBooking.Bootstrap.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o =>
{
    // enum-et si tekst ("Concert") jo si numra
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // v1 kthen entitetet direkt, ky rresht e shmang ciklin Event <-> Seat
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<BookingService>();

var app = builder.Build();

// Krijon databazën nëse nuk ekziston (pa migrations)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();

// Duhet për testet (WebApplicationFactory)
public partial class Program { }