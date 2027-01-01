using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Adapters.Persistence.Repositories;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Integration;

// Four parallel HTTP requests against the real application and a temporary SQLite file, ten rounds for each case.
// The gate holds every request until all four have read the same state, so each round is a real race.
[TestFixture]
public class BookingRaceTests
{
    private const int Requests = 4;
    private const int Rounds = 10;
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private string _dbPath = "";
    private string? _previousConnection;
    private ReadGate _gate = null!;
    private CountingGateway _gateway = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _customerId = "";

    [SetUp]
    public async Task SetUp()
    {
        _previousConnection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        _dbPath = Path.Combine(Path.GetTempPath(), $"tb-race-{Guid.NewGuid():N}.db");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_dbPath}");
        _gate = new ReadGate();
        _gateway = new CountingGateway();
        StartApplication();
        _customerId = (await PostAsync("/api/customers", new
        {
            fullName = "Era Test", email = "era@example.com", phone = "044111222", isStudent = true
        })).GetProperty("id").GetString()!;
    }

    private void StartApplication()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<TimeProvider>(new FixedClock());
            s.AddSingleton<IAuditLog>(new NoOutput());
            s.AddSingleton<INotificationSender>(new NoOutput());
            s.AddSingleton<IPaymentGatewayFactory>(_gateway);
            s.AddScoped<IEventRepository>(p => new GatedEvents(new EventRepository(p.GetRequiredService<AppDbContext>()), _gate));
            s.AddScoped<IBookingRepository>(p => new GatedBookings(new BookingRepository(p.GetRequiredService<AppDbContext>()), _gate));
        }));
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _previousConnection);
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }

    [Test]
    public async Task Reserve_SharedSeat_OneBookingWinsAndLosersLeaveNothing()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var (eventId, seats) = await CreateEventAsync(daysToEvent: 10);

            // Everybody wants the last seat together with one seat of their own.
            var statuses = await RaceAsync(Gate.Events, i => _client.PostAsJsonAsync("/api/bookings",
                new { customerId = _customerId, eventId, seatIds = new[] { seats[i], seats[Requests] } }));

            AssertOneWinner(statuses, HttpStatusCode.Created, round);
            await using var db = CreateContext();
            var bookings = await db.Bookings.Include(b => b.Items).Include(b => b.Tickets)
                .Where(b => b.EventId == eventId).ToListAsync();
            Assert.That(bookings, Has.Count.EqualTo(1));
            Assert.That(bookings[0].Tickets, Is.Empty);
            var reserved = await db.Seats.Where(s => s.EventId == eventId && s.State != SeatState.Available)
                .Select(s => s.Id).ToListAsync();
            Assert.That(reserved, Has.Count.EqualTo(2));
            Assert.That(reserved, Is.EquivalentTo(bookings[0].Items.Select(i => i.SeatId)));
        }
        await using var all = CreateContext();
        Assert.That(all.BookingItems.Count(), Is.EqualTo(Rounds * 2));
    }

    [Test]
    public async Task Pay_SameBooking_ChargesOnceAndCreatesOneTicketPerSeat()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var bookingId = await ReserveAsync(daysToEvent: 10);
            _gateway.Reset();

            var statuses = await RaceAsync(Gate.Bookings, _ => PayAsync(bookingId));

            AssertOneWinner(statuses, HttpStatusCode.OK, round);
            await AssertFinalStateAsync(bookingId, BookingStatus.Paid, SeatState.Sold, tickets: 2);
            // Two seats cost 66.66; 20% student discount is 13.332, rounded to 13.33.
            Assert.That(_gateway.Charges, Is.EqualTo(new[] { 53.33m }));
            Assert.That(_gateway.Refunds, Is.Empty);
        }
    }

    // A concert returns 100% more than 7 days before, 50% from 2 days before and nothing later.
    // Half of 53.33 is 26.665, which AwayFromZero rounds to 26.67.
    [TestCase(10, 53.33)]
    [TestCase(3, 26.67)]
    [TestCase(1, 0)]
    public async Task Cancel_PaidBooking_RefundsAtMostOnce(int daysToEvent, decimal refund)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var bookingId = await ReserveAsync(daysToEvent);
            await PayAsync(bookingId);
            _gateway.Reset();

            var statuses = await RaceAsync(Gate.Bookings, _ => CancelAsync(bookingId));

            AssertOneWinner(statuses, HttpStatusCode.OK, round);
            await AssertFinalStateAsync(bookingId, BookingStatus.Cancelled, SeatState.Available, tickets: 2, refund);
            Assert.That(_gateway.Refunds, Is.EqualTo(refund > 0 ? new[] { refund } : []));
            Assert.That(_gateway.Charges, Is.Empty);
        }
    }

    [Test]
    public async Task Cancel_PendingBooking_NeverCallsTheGateway()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var bookingId = await ReserveAsync(daysToEvent: 10);

            var statuses = await RaceAsync(Gate.Bookings, _ => CancelAsync(bookingId));

            AssertOneWinner(statuses, HttpStatusCode.OK, round);
            await AssertFinalStateAsync(bookingId, BookingStatus.Cancelled, SeatState.Available, tickets: 0);
        }
        Assert.That(_gateway.Charges, Is.Empty);
        Assert.That(_gateway.Refunds, Is.Empty);
    }

    [Test]
    public async Task PayAgainstCancel_OneWinsAndTheGatewayAgreesWithTheDatabase()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var bookingId = await ReserveAsync(daysToEvent: 10);
            _gateway.Reset();

            var statuses = await RaceAsync(Gate.Bookings, i => (i + round) % 2 == 0 ? PayAsync(bookingId) : CancelAsync(bookingId));

            AssertOneWinner(statuses, HttpStatusCode.OK, round);
            await using var db = CreateContext();
            var paid = db.Bookings.Single(b => b.Id == bookingId).Status == BookingStatus.Paid;
            await AssertFinalStateAsync(bookingId,
                paid ? BookingStatus.Paid : BookingStatus.Cancelled,
                paid ? SeatState.Sold : SeatState.Available,
                tickets: paid ? 2 : 0);
            Assert.That(_gateway.Charges, Has.Count.EqualTo(paid ? 1 : 0));
            Assert.That(_gateway.Refunds, Is.Empty);
        }
    }

    [Test]
    public async Task Pay_ApplicationRestartsWithUnknownGatewayResult_IsNotChargedAgain()
    {
        var bookingId = await ReserveAsync(daysToEvent: 10);
        _gateway.PayThrows = true;
        var first = await PayAsync(bookingId);
        _client.Dispose();
        _factory.Dispose();
        _gateway.PayThrows = false;
        StartApplication();

        var pay = await PayAsync(bookingId);
        var cancel = await CancelAsync(bookingId);

        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(pay.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(cancel.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(_gateway.Charges, Has.Count.EqualTo(1));
        Assert.That(_gateway.Refunds, Is.Empty);
        await AssertFinalStateAsync(bookingId, BookingStatus.Pending, SeatState.Reserved, tickets: 0);
    }

    private async Task<HttpStatusCode[]> RaceAsync(Gate gate, Func<int, Task<HttpResponseMessage>> send)
    {
        _gate.Arm(gate, Requests);
        var responses = await Task.WhenAll(Enumerable.Range(0, Requests).Select(i => Task.Run(() => send(i))));
        foreach (var response in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.That(body.EnumerateObject().Select(p => p.Name), Is.EqualTo(new[] { "error" }));
        }
        return responses.Select(r => r.StatusCode).ToArray();
    }

    private static void AssertOneWinner(HttpStatusCode[] statuses, HttpStatusCode success, int round)
    {
        Assert.That(statuses.Count(s => s == success), Is.EqualTo(1), $"round {round}: {string.Join(", ", statuses)}");
        Assert.That(statuses.Count(s => s == HttpStatusCode.Conflict), Is.EqualTo(Requests - 1));
    }

    private async Task AssertFinalStateAsync(Guid bookingId, BookingStatus status, SeatState seats, int tickets, decimal refund = 0)
    {
        await using var db = CreateContext();
        var booking = await db.Bookings.Include(b => b.Items).Include(b => b.Tickets).SingleAsync(b => b.Id == bookingId);
        var seatIds = booking.Items.Select(i => i.SeatId).ToList();
        var states = await db.Seats.Where(s => seatIds.Contains(s.Id)).Select(s => s.State).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(booking.Status, Is.EqualTo(status));
            Assert.That(booking.Tickets, Has.Count.EqualTo(tickets));
            Assert.That(booking.RefundAmount, Is.EqualTo(refund));
            Assert.That(states, Is.EqualTo(new[] { seats, seats }));
        });
    }

    private async Task<(Guid EventId, Guid[] SeatIds)> CreateEventAsync(int daysToEvent)
    {
        var ev = await PostAsync("/api/events", new
        {
            name = "Race", venue = "Hall", date = Now.AddDays(daysToEvent), type = "Concert",
            seats = new[] { new { category = "Standard", count = 6, price = 33.33m } }
        });
        return (ev.GetProperty("id").GetGuid(),
            ev.GetProperty("seats").EnumerateArray().Select(s => s.GetProperty("id").GetGuid()).ToArray());
    }

    private async Task<Guid> ReserveAsync(int daysToEvent)
    {
        var (eventId, seats) = await CreateEventAsync(daysToEvent);
        var booking = await PostAsync("/api/bookings", new { customerId = _customerId, eventId, seatIds = seats[..2] });
        return booking.GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> PayAsync(Guid bookingId)
        => _client.PostAsJsonAsync($"/api/bookings/{bookingId}/pay", new { method = "Card" });

    private Task<HttpResponseMessage> CancelAsync(Guid bookingId)
        => _client.PostAsync($"/api/bookings/{bookingId}/cancel", null);

    private async Task<JsonElement> PostAsync(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private AppDbContext CreateContext()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_dbPath}").Options);

    private enum Gate { None, Events, Bookings }

    private sealed class ReadGate
    {
        private readonly object _lock = new();
        private TaskCompletionSource _open = new();
        private Gate _armed;
        private int _missing;

        public void Arm(Gate gate, int requests)
        {
            lock (_lock)
            {
                _open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _missing = requests;
                _armed = gate;
            }
        }

        public Task WaitAsync(Gate gate)
        {
            lock (_lock)
            {
                if (_armed != gate)
                    return Task.CompletedTask;
                if (--_missing == 0)
                {
                    _armed = Gate.None;
                    _open.SetResult();
                }
                return _open.Task.WaitAsync(TimeSpan.FromSeconds(20));
            }
        }
    }

    private sealed class GatedEvents(IEventRepository inner, ReadGate gate) : IEventRepository
    {
        public Task AddAsync(Event ev) => inner.AddAsync(ev);

        public Task<IReadOnlyList<Event>> GetAllAsync() => inner.GetAllAsync();

        public Task<bool> ExistsAsync(Guid id) => inner.ExistsAsync(id);

        public Task<IReadOnlyList<Seat>> GetAvailableSeatsAsync(Guid eventId) => inner.GetAvailableSeatsAsync(eventId);

        public Task<IReadOnlyList<Seat>> GetSeatsByIdsAsync(IEnumerable<Guid> seatIds) => inner.GetSeatsByIdsAsync(seatIds);

        public async Task<Event?> GetByIdAsync(Guid id)
        {
            var ev = await inner.GetByIdAsync(id);
            await gate.WaitAsync(Gate.Events);
            return ev;
        }
    }

    private sealed class GatedBookings(IBookingRepository inner, ReadGate gate) : IBookingRepository
    {
        public Task AddAsync(Booking booking) => inner.AddAsync(booking);

        public async Task<Booking?> GetByIdAsync(Guid id)
        {
            var booking = await inner.GetByIdAsync(id);
            await gate.WaitAsync(Gate.Bookings);
            return booking;
        }
    }

    private sealed class CountingGateway : IPaymentGatewayFactory, IPaymentGateway
    {
        public ConcurrentQueue<decimal> Charges { get; } = new();
        public ConcurrentQueue<decimal> Refunds { get; } = new();
        public bool PayThrows { get; set; }

        public void Reset()
        {
            Charges.Clear();
            Refunds.Clear();
        }

        public IPaymentGateway Create(PaymentMethod method) => this;

        public PaymentResult Pay(decimal amount, string customerEmail)
        {
            Charges.Enqueue(amount);
            if (PayThrows)
                throw new TimeoutException();
            return new PaymentResult(true, "tx-" + Guid.NewGuid());
        }

        public void Refund(string transactionId, decimal amount) => Refunds.Enqueue(amount);
    }

    private sealed class NoOutput : INotificationSender, IAuditLog
    {
        public void BookingConfirmed(Customer customer, Booking booking) { }
        public void BookingCancelled(Customer customer, Booking booking) { }
        public void Write(string message) { }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
