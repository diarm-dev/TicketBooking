using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Integration;

// Full V2 flows over HTTP with a fixed clock; refunds and notifications are recorded.
[TestFixture]
public class BookingFlowTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private string _dbPath = "";
    private string? _previousConnection;
    private Recorder _recorder = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _previousConnection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        _dbPath = Path.Combine(Path.GetTempPath(), $"tb-flow-{Guid.NewGuid():N}.db");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_dbPath}");
        _recorder = new Recorder();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<TimeProvider>(new FixedClock());
            s.AddSingleton<IAuditLog>(_recorder);
            s.AddSingleton<INotificationSender>(_recorder);
            s.AddSingleton<IPaymentGatewayFactory>(_recorder);
        }));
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

    // Exact limits of the refund table. Two seats cost 200 without a discount.
    [TestCase("Concert", 7 * 24 * 60 + 1, 200)]
    [TestCase("Concert", 7 * 24 * 60, 100)]
    [TestCase("Concert", 2 * 24 * 60, 100)]
    [TestCase("Concert", 2 * 24 * 60 - 1, 0)]
    [TestCase("Conference", 2 * 24 * 60, 200)]
    [TestCase("Conference", 2 * 24 * 60 - 1, 0)]
    [TestCase("Match", 20 * 24 * 60, 0)]
    public async Task Cancel_PaidBooking_RefundsOnceAndReleasesSeats(string type, int minutesToEvent, int refund)
    {
        var (eventId, bookingId) = await ReserveAsync(type, minutesToEvent, seatCount: 2);
        await _client.PostAsJsonAsync($"/api/bookings/{bookingId}/pay", new { method = "Card" });

        var cancelled = await JsonAsync(await _client.PostAsync($"/api/bookings/{bookingId}/cancel", null));
        var second = await _client.PostAsync($"/api/bookings/{bookingId}/cancel", null);

        Assert.That(cancelled.GetProperty("refundAmount").GetDecimal(), Is.EqualTo((decimal)refund));
        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(_recorder.Refunds, Is.EqualTo(refund > 0 ? new[] { (decimal)refund } : []));
        Assert.That(await AvailableSeatsAsync(eventId), Is.EqualTo(12));
        Assert.That(_recorder.Cancelled, Is.EqualTo(1));
    }

    [Test]
    public async Task Cancel_PendingBooking_ReleasesSeatsWithoutRefundOrNotification()
    {
        var (eventId, bookingId) = await ReserveAsync("Concert", 20 * 24 * 60, seatCount: 2);

        var response = await _client.PostAsync($"/api/bookings/{bookingId}/cancel", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(_recorder.Refunds, Is.Empty);
        Assert.That(_recorder.Cancelled, Is.Zero);
        Assert.That(await AvailableSeatsAsync(eventId), Is.EqualTo(12));
    }

    [Test]
    public async Task Cancel_DiscountedBooking_RefundsPriceAfterDiscount()
    {
        // 5 seats: 500 - 10% group = 450; concert at 3 days refunds 50%.
        var (_, bookingId) = await ReserveAsync("Concert", 3 * 24 * 60, seatCount: 5);
        await _client.PostAsJsonAsync($"/api/bookings/{bookingId}/pay", new { method = "Cash" });

        var cancelled = await JsonAsync(await _client.PostAsync($"/api/bookings/{bookingId}/cancel", null));

        Assert.That(cancelled.GetProperty("refundAmount").GetDecimal(), Is.EqualTo(225m));
    }

    [Test]
    public async Task Pay_PendingBooking_IssuesOneTicketPerSeatAndNotifiesOnce()
    {
        var (_, bookingId) = await ReserveAsync("Conference", 20 * 24 * 60, seatCount: 3);

        var paid = await JsonAsync(await _client.PostAsJsonAsync($"/api/bookings/{bookingId}/pay", new { method = "PayPal" }));

        var ticketSeats = paid.GetProperty("tickets").EnumerateArray().Select(t => t.GetProperty("seatId").GetGuid());
        var itemSeats = paid.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("seatId").GetGuid());
        Assert.That(ticketSeats, Is.EquivalentTo(itemSeats));
        Assert.That(_recorder.Confirmed, Is.EqualTo(1));
        Assert.That(_recorder.Audit, Has.Some.EqualTo($"Booking paid {bookingId} via PayPal"));
    }

    [TestCase("Concert", 7)]
    [TestCase("Conference", 11)]
    [TestCase("Match", 5)]
    public async Task Reserve_OneSeatOverTheLimit_Returns409AndKeepsSeatsAvailable(string type, int seatCount)
    {
        var (customerId, eventId, seatIds) = await ArrangeAsync(type, 20 * 24 * 60);

        var response = await _client.PostAsJsonAsync("/api/bookings",
            new { customerId, eventId, seatIds = seatIds.Take(seatCount) });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await AvailableSeatsAsync(eventId), Is.EqualTo(12));
    }

    private async Task<(Guid EventId, Guid BookingId)> ReserveAsync(string type, int minutesToEvent, int seatCount)
    {
        var (customerId, eventId, seatIds) = await ArrangeAsync(type, minutesToEvent);
        var response = await _client.PostAsJsonAsync("/api/bookings",
            new { customerId, eventId, seatIds = seatIds.Take(seatCount) });
        return (eventId, (await JsonAsync(response)).GetProperty("id").GetGuid());
    }

    private async Task<(Guid CustomerId, Guid EventId, List<Guid> SeatIds)> ArrangeAsync(string type, int minutesToEvent)
    {
        var customer = await JsonAsync(await _client.PostAsJsonAsync("/api/customers",
            new { fullName = "Era Test", email = "era@test.com" }));
        var ev = await JsonAsync(await _client.PostAsJsonAsync("/api/events", new
        {
            name = "Test event", venue = "Test hall", type, date = Now.AddMinutes(minutesToEvent),
            seats = new[] { new { category = "Standard", count = 12, price = 100m } }
        }));
        var seatIds = ev.GetProperty("seats").EnumerateArray().Select(s => s.GetProperty("id").GetGuid()).ToList();
        return (customer.GetProperty("id").GetGuid(), ev.GetProperty("id").GetGuid(), seatIds);
    }

    private async Task<int> AvailableSeatsAsync(Guid eventId)
        => (await JsonAsync(await _client.GetAsync($"/api/events/{eventId}/seats"))).GetArrayLength();

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.IsSuccessStatusCode, Is.True, text);
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Now);
    }

    private sealed class Recorder : IPaymentGatewayFactory, IPaymentGateway, INotificationSender, IAuditLog
    {
        public List<decimal> Refunds { get; } = [];
        public List<string> Audit { get; } = [];
        public int Confirmed { get; private set; }
        public int Cancelled { get; private set; }

        public IPaymentGateway Create(PaymentMethod method) => this;
        public PaymentResult Pay(decimal amount, string customerEmail) => new(true, "TX-1");
        public void Refund(string transactionId, decimal amount) => Refunds.Add(amount);
        public void BookingConfirmed(Customer customer, Booking booking) => Confirmed++;
        public void BookingCancelled(Customer customer, Booking booking) => Cancelled++;
        public void Write(string message) => Audit.Add(message);
    }
}
