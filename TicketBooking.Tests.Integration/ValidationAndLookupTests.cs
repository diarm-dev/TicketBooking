using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TicketBooking.Tests.Integration;

// Requests that V1 rejected or answered but the characterization tests do not cover.
[TestFixture]
public class ValidationAndLookupTests
{
    private string _dbPath = "";
    private string? _previousConnection;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _previousConnection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        _dbPath = Path.Combine(Path.GetTempPath(), $"tb-validation-{Guid.NewGuid():N}.db");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_dbPath}");
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _previousConnection);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }

    [TestCase("", "a@test.com")]
    [TestCase("Era", " ")]
    public async Task CreateCustomer_BlankField_Returns400(string fullName, string email)
    {
        var response = await _client.PostAsJsonAsync("/api/customers", new { fullName, email });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "fullName and email are required");
    }

    [Test]
    public async Task GetCustomer_ExistingAndUnknown_Returns200Or404()
    {
        var id = await CreateCustomerAsync();

        var found = await JsonAsync(await _client.GetAsync($"/api/customers/{id}"));
        var missing = await _client.GetAsync($"/api/customers/{Guid.NewGuid()}");

        Assert.That(found.GetProperty("email").GetString(), Is.EqualTo("era@test.com"));
        await AssertErrorAsync(missing, HttpStatusCode.NotFound, "customer not found");
    }

    [Test]
    public async Task GetEvents_AfterCreate_ListsEventWithSeats()
    {
        var created = await CreateEventAsync(daysToEvent: 10);

        var events = await JsonAsync(await _client.GetAsync("/api/events"));

        Assert.That(events.GetArrayLength(), Is.EqualTo(1));
        Assert.That(events[0].GetProperty("id").GetGuid(), Is.EqualTo(created.EventId));
        Assert.That(events[0].GetProperty("seats").GetArrayLength(), Is.EqualTo(2));
    }

    [Test]
    public async Task GetAvailableSeats_UnknownEvent_Returns404()
    {
        var response = await _client.GetAsync($"/api/events/{Guid.NewGuid()}/seats");

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "event not found");
    }

    [TestCase("", 1, 10, "name and venue are required")]
    [TestCase("Concert", 0, 10, "seat group count must be > 0 and price >= 0")]
    [TestCase("Concert", 1, -1, "seat group count must be > 0 and price >= 0")]
    public async Task CreateEvent_InvalidData_Returns400(string name, int count, decimal price, string error)
    {
        var response = await _client.PostAsJsonAsync("/api/events", new
        {
            name, venue = "Hall", type = "Concert", date = DateTime.UtcNow.AddDays(10),
            seats = new[] { new { category = "Standard", count, price } }
        });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, error);
    }

    [Test]
    public async Task CreateEvent_WithoutSeatGroups_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/events", new
        {
            name = "Concert", venue = "Hall", type = "Concert", date = DateTime.UtcNow.AddDays(10), seats = Array.Empty<object>()
        });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "at least one seat group is required");
    }

    [Test]
    public async Task Reserve_EmptyOrDuplicateSeats_Returns400()
    {
        var customerId = await CreateCustomerAsync();
        var (eventId, seatId) = await CreateEventAsync(daysToEvent: 10);

        var empty = await ReserveAsync(customerId, eventId);
        var duplicate = await ReserveAsync(customerId, eventId, seatId, seatId);

        await AssertErrorAsync(empty, HttpStatusCode.BadRequest, "seatIds is required");
        await AssertErrorAsync(duplicate, HttpStatusCode.BadRequest, "duplicate seatIds");
    }

    [Test]
    public async Task Reserve_PastEvent_Returns409()
    {
        var customerId = await CreateCustomerAsync();
        var (eventId, seatId) = await CreateEventAsync(daysToEvent: -1);

        var response = await ReserveAsync(customerId, eventId, seatId);

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "event has already passed");
    }

    private Task<HttpResponseMessage> ReserveAsync(Guid customerId, Guid eventId, params Guid[] seatIds)
        => _client.PostAsJsonAsync("/api/bookings", new { customerId, eventId, seatIds });

    private async Task<Guid> CreateCustomerAsync()
    {
        var customer = await JsonAsync(await _client.PostAsJsonAsync("/api/customers",
            new { fullName = "Era", email = "era@test.com" }));
        return customer.GetProperty("id").GetGuid();
    }

    private async Task<(Guid EventId, Guid SeatId)> CreateEventAsync(int daysToEvent)
    {
        var ev = await JsonAsync(await _client.PostAsJsonAsync("/api/events", new
        {
            name = "Concert", venue = "Hall", type = "Concert", date = DateTime.UtcNow.AddDays(daysToEvent),
            seats = new[] { new { category = "Standard", count = 2, price = 10m } }
        }));
        return (ev.GetProperty("id").GetGuid(), ev.GetProperty("seats")[0].GetProperty("id").GetGuid());
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.IsSuccessStatusCode, Is.True, text);
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string error)
    {
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());

        Assert.That(response.StatusCode, Is.EqualTo(status));
        Assert.That(body.GetProperty("error").GetString(), Is.EqualTo(error));
    }
}
