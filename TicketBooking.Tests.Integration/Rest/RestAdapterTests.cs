using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TicketBooking.Adapters.Rest.Controllers;
using TicketBooking.Adapters.Rest.ExceptionHandling;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Integration.Rest;

// Hosts only the REST adapter in memory; the application services are stubs.
[TestFixture]
public class RestAdapterTests
{
    private static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private StubServices _services = null!;
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task SetUp()
    {
        _services = new StubServices();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddControllers()
            .AddApplicationPart(typeof(BookingsController).Assembly)
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddSingleton<IEventService>(_services);
        builder.Services.AddSingleton<ICustomerService>(_services);
        builder.Services.AddSingleton<IBookingService>(_services);

        _app = builder.Build();
        _app.UseExceptionHandler(_ => { });
        _app.MapControllers();
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    [TearDown]
    public async Task TearDown()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private static async Task<JsonElement> JsonOf(HttpResponseMessage response)
        => JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());

    private static IEnumerable<string> Fields(JsonElement element)
        => element.EnumerateObject().Select(p => p.Name);

    private static StringContent RawJson(string json) => new(json, Encoding.UTF8, "application/json");

    // ---------- successful requests ----------

    [Test]
    public async Task CreateEvent_ValidRequest_Returns201WithLocationAndMapsCommand()
    {
        _services.Event = new Event { Id = Id, Name = "Concert", Type = EventType.Concert };

        var response = await _client.PostAsync("/api/events", RawJson(
            """{"name":"Concert","date":"2027-06-01T20:00:00Z","venue":"Arena","type":"Concert","seats":[{"category":"VIP","count":2,"price":80.5}]}"""));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/api/Events/{Id}").IgnoreCase);
        Assert.That(_services.EventCommand!.Venue, Is.EqualTo("Arena"));
        Assert.That(_services.EventCommand.Seats.Single().Price, Is.EqualTo(80.5m));
        Assert.That(_services.EventCommand.Seats.Single().Category, Is.EqualTo(SeatCategory.VIP));
    }

    [Test]
    public async Task GetEvents_SavedEvent_KeepsV1FieldsAndTextEnums()
    {
        _services.Event = new Event { Id = Id, Type = EventType.Match, Seats = { new Seat { State = SeatState.Sold } } };

        var json = await JsonOf(await _client.GetAsync("/api/events"));

        var ev = json.EnumerateArray().Single();
        Assert.That(Fields(ev), Is.EqualTo(new[] { "id", "name", "date", "venue", "type", "seats" }));
        Assert.That(ev.GetProperty("type").GetString(), Is.EqualTo("Match"));
        var seat = ev.GetProperty("seats").EnumerateArray().Single();
        Assert.That(Fields(seat), Is.EqualTo(new[] { "id", "eventId", "number", "category", "price", "state" }));
        Assert.That(seat.GetProperty("state").GetString(), Is.EqualTo("Sold"));
    }

    [Test]
    public async Task GetAvailableSeats_SavedEvent_ReturnsSeatList()
    {
        _services.Event = new Event { Seats = { new Seat { Number = 7, Price = 12.50m } } };

        var json = await JsonOf(await _client.GetAsync($"/api/events/{Id}/seats"));

        Assert.That(json.EnumerateArray().Single().GetProperty("number").GetInt32(), Is.EqualTo(7));
    }

    [Test]
    public async Task CreateCustomer_ValidRequest_Returns201WithV1Fields()
    {
        _services.Customer = new Customer { Id = Id, FullName = "Era", Email = "era@test.com", IsStudent = true };

        var response = await _client.PostAsJsonAsync("/api/customers",
            new { fullName = "Era", email = "era@test.com", isStudent = true });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(Fields(await JsonOf(response)),
            Is.EqualTo(new[] { "id", "fullName", "email", "phone", "isStudent" }));
        Assert.That(_services.CustomerCommand!.IsStudent, Is.True);
        Assert.That(_services.CustomerCommand.Phone, Is.Null);
    }

    [Test]
    public async Task Reserve_ValidRequest_Returns201WithV1Fields()
    {
        _services.Booking = new Booking { Id = Id, TotalPrice = 160m, DiscountName = "Student", Items = { new BookingItem() } };

        var response = await _client.PostAsJsonAsync("/api/bookings",
            new { customerId = Id, eventId = Id, seatIds = new[] { Id } });

        var json = await JsonOf(response);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(Fields(json), Is.EqualTo(new[]
        {
            "id", "eventId", "customerId", "items", "tickets", "subtotal", "discountName", "discountAmount",
            "totalPrice", "status", "paymentMethod", "transactionId", "refundAmount", "createdAt", "paidAt", "cancelledAt"
        }));
        Assert.That(json.GetProperty("status").GetString(), Is.EqualTo("Pending"));
        Assert.That(json.GetProperty("paymentMethod").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(Fields(json.GetProperty("items")[0]), Is.EqualTo(new[] { "id", "bookingId", "seatId", "price" }));
        Assert.That(_services.ReservedSeatIds, Is.EqualTo(new[] { Id }));
    }

    [Test]
    public async Task Pay_ValidMethod_Returns200WithTickets()
    {
        _services.Booking = new Booking
        {
            Status = BookingStatus.Paid, PaymentMethod = PaymentMethod.PayPal, Tickets = { new Ticket { Code = "TCK-1" } }
        };

        var response = await _client.PostAsJsonAsync($"/api/bookings/{Id}/pay", new { method = "PayPal" });

        var json = await JsonOf(response);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(_services.PaidWith, Is.EqualTo(PaymentMethod.PayPal));
        Assert.That(json.GetProperty("paymentMethod").GetString(), Is.EqualTo("PayPal"));
        Assert.That(Fields(json.GetProperty("tickets")[0]), Is.EqualTo(new[] { "id", "bookingId", "seatId", "code" }));
    }

    [Test]
    public async Task Cancel_PaidBooking_Returns200WithRefund()
    {
        _services.Booking = new Booking { Status = BookingStatus.Cancelled, RefundAmount = 80m };

        var response = await _client.PostAsync($"/api/bookings/{Id}/cancel", null);

        var json = await JsonOf(response);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(json.GetProperty("status").GetString(), Is.EqualTo("Cancelled"));
        Assert.That(json.GetProperty("refundAmount").GetDecimal(), Is.EqualTo(80m));
    }

    // ---------- invalid bodies ----------

    [TestCase("/api/events", """{"name":null,"venue":"Arena"}""")]
    [TestCase("/api/events", """{"name":"A","venue":"B","type":"Opera"}""")]
    [TestCase("/api/customers", """{"fullName":"Era","email":null}""")]
    [TestCase("/api/customers", "{not json")]
    [TestCase("/api/bookings", """{"seatIds":null}""")]
    [TestCase("/api/bookings/11111111-1111-1111-1111-111111111111/pay", """{"method":"Bitcoin"}""")]
    public async Task Post_InvalidBody_Returns400(string url, string body)
    {
        var response = await _client.PostAsync(url, RawJson(body));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // V1 answers missing or blank names with {"error": "..."}, not with ASP.NET's ProblemDetails,
    // so these requests must reach the service instead of failing model validation.
    [TestCase("/api/events", "{}")]
    [TestCase("/api/events", """{"name":" ","venue":"Arena"}""")]
    [TestCase("/api/customers", "{}")]
    [TestCase("/api/customers", """{"fullName":"","email":""}""")]
    public async Task Post_MissingOrBlankText_LeavesValidationToService(string url, string body)
    {
        _services.Failure = new ValidationException("rejected by service");

        var response = await _client.PostAsync(url, RawJson(body));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("""{"error":"rejected by service"}"""));
    }

    // ---------- exception mapping ----------

    private static IEnumerable<TestCaseData> DomainFailures()
    {
        yield return new TestCaseData(new ValidationException("seatIds is required"), 400).SetArgDisplayNames("Validation");
        yield return new TestCaseData(new NotFoundException("booking not found"), 404).SetArgDisplayNames("NotFound");
        yield return new TestCaseData(new ConflictException("email already exists"), 409).SetArgDisplayNames("Conflict");
        yield return new TestCaseData(new PaymentFailedException("payment failed"), 422).SetArgDisplayNames("PaymentFailed");
    }

    [TestCaseSource(nameof(DomainFailures))]
    public async Task HandleException_DomainException_ReturnsMappedStatusAndErrorBody(Exception failure, int expectedStatus)
    {
        _services.Failure = failure;

        var response = await _client.GetAsync($"/api/bookings/{Id}");

        var json = await JsonOf(response);
        Assert.That((int)response.StatusCode, Is.EqualTo(expectedStatus));
        Assert.That(Fields(json), Is.EqualTo(new[] { "error" }));
        Assert.That(json.GetProperty("error").GetString(), Is.EqualTo(failure.Message));
    }

    [Test]
    public async Task HandleException_UnexpectedException_Returns500WithoutInternalDetails()
    {
        _services.Failure = new InvalidOperationException("secret connection string");

        var response = await _client.GetAsync($"/api/customers/{Id}");

        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(body, Is.EqualTo("""{"error":"an unexpected error occurred"}"""));
    }
}
