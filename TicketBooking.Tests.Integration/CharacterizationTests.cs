using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace TicketBooking.Tests.Integration;

// Teste karakterizuese: e fiksojnë sjelljen e v1 përmes HTTP, para refaktorimit.
// Databaza është një skedar i përkohshëm SQLite për çdo ekzekutim.
[TestFixture]
public class CharacterizationTests
{
    private string _dbPath = "";
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"tb-test-{Guid.NewGuid():N}.db");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_dbPath}");
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { File.Delete(_dbPath); } catch { /* nuk është kritike */ }
    }

    // ---------- ndihmës ----------

    private static string Iso(int daysAhead) => DateTime.UtcNow.AddDays(daysAhead).ToString("o");

    private static async Task<JsonElement> Parse(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text)) return default;
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }

    private async Task<JsonElement> Post(string url, object? body, HttpStatusCode expected)
    {
        var response = body == null ? await _client.PostAsync(url, null) : await _client.PostAsJsonAsync(url, body);
        Assert.That(response.StatusCode, Is.EqualTo(expected), await response.Content.ReadAsStringAsync());
        return await Parse(response);
    }

    private async Task<JsonElement> Get(string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await _client.GetAsync(url);
        Assert.That(response.StatusCode, Is.EqualTo(expected), await response.Content.ReadAsStringAsync());
        return await Parse(response);
    }

    private async Task<(Guid EventId, List<Guid> SeatIds)> CreateEvent(string type, int daysAhead, int seatCount = 10, decimal price = 100m)
    {
        var ev = await Post("/api/events", new
        {
            name = "Test event",
            date = Iso(daysAhead),
            venue = "Test hall",
            type,
            seats = new[] { new { category = "Standard", count = seatCount, price } }
        }, HttpStatusCode.Created);

        var eventId = ev.GetProperty("id").GetGuid();
        var seats = await Get($"/api/events/{eventId}/seats");
        var seatIds = seats.EnumerateArray().Select(s => s.GetProperty("id").GetGuid()).ToList();
        return (eventId, seatIds);
    }

    private async Task<(Guid Id, string Email)> CreateCustomer(bool isStudent = false, string domain = "test.com")
    {
        var email = $"{Guid.NewGuid():N}@{domain}";
        var customer = await Post("/api/customers", new { fullName = "Test User", email, phone = "044111222", isStudent }, HttpStatusCode.Created);
        return (customer.GetProperty("id").GetGuid(), email);
    }

    private async Task<JsonElement> Reserve(Guid customerId, Guid eventId, IEnumerable<Guid> seatIds)
    {
        return await Post("/api/bookings", new { customerId, eventId, seatIds = seatIds.ToList() }, HttpStatusCode.Created);
    }

    // ---------- rrjedha e plotë ----------

    [Test]
    public async Task FullFlow_StudentReservesPaysAndCancels()
    {
        var (eventId, seatIds) = await CreateEvent("Concert", 60);
        var (customerId, _) = await CreateCustomer(isStudent: true);

        var booking = await Reserve(customerId, eventId, seatIds.Take(2));
        var bookingId = booking.GetProperty("id").GetGuid();
        Assert.That(booking.GetProperty("status").GetString(), Is.EqualTo("Pending"));
        Assert.That(booking.GetProperty("discountName").GetString(), Is.EqualTo("Student"));
        Assert.That(booking.GetProperty("totalPrice").GetDecimal(), Is.EqualTo(160m));

        var seatsAfterReserve = await Get($"/api/events/{eventId}/seats");
        Assert.That(seatsAfterReserve.GetArrayLength(), Is.EqualTo(8));

        var paid = await Post($"/api/bookings/{bookingId}/pay", new { method = "Card" }, HttpStatusCode.OK);
        Assert.That(paid.GetProperty("status").GetString(), Is.EqualTo("Paid"));
        Assert.That(paid.GetProperty("tickets").GetArrayLength(), Is.EqualTo(2));

        var cancelled = await Post($"/api/bookings/{bookingId}/cancel", null, HttpStatusCode.OK);
        Assert.That(cancelled.GetProperty("status").GetString(), Is.EqualTo("Cancelled"));
        Assert.That(cancelled.GetProperty("refundAmount").GetDecimal(), Is.EqualTo(160m));

        var seatsAfterCancel = await Get($"/api/events/{eventId}/seats");
        Assert.That(seatsAfterCancel.GetArrayLength(), Is.EqualTo(10));
    }

    // ---------- zbritjet ----------

    [Test]
    public async Task EarlyBird_AppliesWhenEventIsFarAway()
    {
        var (eventId, seatIds) = await CreateEvent("Concert", 60);
        var (customerId, _) = await CreateCustomer();

        var booking = await Reserve(customerId, eventId, seatIds.Take(2));

        Assert.That(booking.GetProperty("discountName").GetString(), Is.EqualTo("EarlyBird"));
        Assert.That(booking.GetProperty("totalPrice").GetDecimal(), Is.EqualTo(170m));
    }

    [Test]
    public async Task Group_AppliesWithFiveSeats()
    {
        var (eventId, seatIds) = await CreateEvent("Conference", 10);
        var (customerId, _) = await CreateCustomer();

        var booking = await Reserve(customerId, eventId, seatIds.Take(5));

        Assert.That(booking.GetProperty("discountName").GetString(), Is.EqualTo("Group"));
        Assert.That(booking.GetProperty("totalPrice").GetDecimal(), Is.EqualTo(450m));
    }

    [Test]
    public async Task NoDiscount_ForShortNoticeNonStudentSmallBooking()
    {
        var (eventId, seatIds) = await CreateEvent("Concert", 10);
        var (customerId, _) = await CreateCustomer();

        var booking = await Reserve(customerId, eventId, seatIds.Take(2));

        Assert.That(booking.GetProperty("discountName").GetString(), Is.EqualTo("NoDiscount"));
        Assert.That(booking.GetProperty("totalPrice").GetDecimal(), Is.EqualTo(200m));
    }

    // ---------- rimbursimi sipas llojit të eventit ----------

    [TestCase("Concert", 10, 200)]
    [TestCase("Concert", 5, 100)]
    [TestCase("Concert", 1, 0)]
    [TestCase("Conference", 5, 200)]
    [TestCase("Conference", 1, 0)]
    [TestCase("Match", 10, 0)]
    public async Task Cancel_PaidBooking_RefundDependsOnEventTypeAndTime(string type, int daysAhead, int expectedRefund)
    {
        var (eventId, seatIds) = await CreateEvent(type, daysAhead);
        var (customerId, _) = await CreateCustomer();
        var booking = await Reserve(customerId, eventId, seatIds.Take(2));
        var bookingId = booking.GetProperty("id").GetGuid();
        await Post($"/api/bookings/{bookingId}/pay", new { method = "PayPal" }, HttpStatusCode.OK);

        var cancelled = await Post($"/api/bookings/{bookingId}/cancel", null, HttpStatusCode.OK);

        Assert.That(cancelled.GetProperty("refundAmount").GetDecimal(), Is.EqualTo((decimal)expectedRefund));
    }

    // ---------- gabimet ----------

    [Test]
    public async Task GetBooking_Missing_Returns404()
    {
        await Get($"/api/bookings/{Guid.NewGuid()}", HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Reserve_SeatAlreadyTaken_Returns409()
    {
        var (eventId, seatIds) = await CreateEvent("Concert", 10);
        var (first, _) = await CreateCustomer();
        var (second, _) = await CreateCustomer();

        await Reserve(first, eventId, seatIds.Take(1));

        await Post("/api/bookings", new { customerId = second, eventId, seatIds = seatIds.Take(1).ToList() }, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Pay_Twice_Returns409()
    {
        var (eventId, seatIds) = await CreateEvent("Concert", 10);
        var (customerId, _) = await CreateCustomer();
        var booking = await Reserve(customerId, eventId, seatIds.Take(1));
        var bookingId = booking.GetProperty("id").GetGuid();

        await Post($"/api/bookings/{bookingId}/pay", new { method = "Card" }, HttpStatusCode.OK);

        await Post($"/api/bookings/{bookingId}/pay", new { method = "Card" }, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Pay_WhenGatewayFails_Returns422AndBookingStaysPending()
    {
        var (eventId, seatIds) = await CreateEvent("Concert", 10);
        var (customerId, _) = await CreateCustomer(domain: "fail.test");
        var booking = await Reserve(customerId, eventId, seatIds.Take(1));
        var bookingId = booking.GetProperty("id").GetGuid();

        await Post($"/api/bookings/{bookingId}/pay", new { method = "Card" }, HttpStatusCode.UnprocessableEntity);

        var after = await Get($"/api/bookings/{bookingId}");
        Assert.That(after.GetProperty("status").GetString(), Is.EqualTo("Pending"));
    }

    [Test]
    public async Task Reserve_TooManySeatsForEventType_Returns409()
    {
        var (eventId, seatIds) = await CreateEvent("Match", 10);
        var (customerId, _) = await CreateCustomer();

        await Post("/api/bookings", new { customerId, eventId, seatIds = seatIds.Take(5).ToList() }, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task CreateCustomer_DuplicateEmail_Returns409()
    {
        var (_, email) = await CreateCustomer();

        await Post("/api/customers", new { fullName = "Other", email, phone = "1", isStudent = false }, HttpStatusCode.Conflict);
    }
}