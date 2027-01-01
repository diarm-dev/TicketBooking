using Microsoft.EntityFrameworkCore;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Adapters.Persistence.Repositories;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Discounts;
using TicketBooking.Domain.Policies.Factories;
using TicketBooking.Domain.Services;

namespace TicketBooking.Tests.Integration.Persistence;

// Every test lets a second request finish after the first one has read its data and before it saves.
// The order is fixed, so the tests need no threads or delays and always give the same result.
[TestFixture]
public class BookingConcurrencyTests
{
    private SqliteTestDatabase _database = null!;
    private RecordingGateway _gateway = null!;
    private Customer _customer = null!;
    private Event _event = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new SqliteTestDatabase();
        _gateway = new RecordingGateway();
        _customer = TestData.Customer();
        _event = TestData.EventWithSeats();
        await using var db = _database.CreateContext();
        db.AddRange(_customer, _event);
        await db.SaveChangesAsync();
    }

    [TearDown]
    public void TearDown() => _database.Dispose();

    [Test]
    public async Task Reserve_SeatTakenBeforeSave_IsRejectedAndSavesNothing()
    {
        Assert.ThrowsAsync<ConflictException>(() => Interrupted(
            first => first.ReserveAsync(_customer.Id, _event.Id, [_event.Seats[0].Id, _event.Seats[1].Id]),
            second => second.ReserveAsync(_customer.Id, _event.Id, [_event.Seats[1].Id])));

        await using var db = _database.CreateContext();
        Assert.Multiple(() =>
        {
            Assert.That(db.Bookings.Count(), Is.EqualTo(1));
            Assert.That(SeatState(db, 0), Is.EqualTo(Domain.Api.Model.SeatState.Available));
            Assert.That(SeatState(db, 1), Is.EqualTo(Domain.Api.Model.SeatState.Reserved));
        });
    }

    [Test]
    public async Task Cancel_Twice_RefundsOnce()
    {
        var id = await ReserveOneSeat();
        await Service().PayAsync(id, PaymentMethod.Card);

        Assert.ThrowsAsync<ConflictException>(() => Interrupted(first => first.CancelAsync(id), second => second.CancelAsync(id)));

        Assert.That(_gateway.Refunds, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Pay_Twice_KeepsOneChargeAndOneTicket()
    {
        var id = await ReserveOneSeat();

        Assert.ThrowsAsync<ConflictException>(() => Interrupted(
            first => first.PayAsync(id, PaymentMethod.Card), second => second.PayAsync(id, PaymentMethod.Card)));

        await using var db = _database.CreateContext();
        var booking = await db.Bookings.Include(b => b.Tickets).SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(_gateway.Charges.Except(_gateway.Refunds), Is.EqualTo(new[] { booking.TransactionId }));
            Assert.That(booking.Tickets, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task Pay_CancelledBeforeSave_ReturnsTheMoneyAndLeavesTheSeatFree()
    {
        var id = await ReserveOneSeat();

        Assert.ThrowsAsync<ConflictException>(() => Interrupted(
            first => first.PayAsync(id, PaymentMethod.Card), second => second.CancelAsync(id)));

        await using var db = _database.CreateContext();
        var booking = await db.Bookings.Include(b => b.Tickets).SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(booking.Status, Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(booking.Tickets, Is.Empty);
            Assert.That(SeatState(db, 0), Is.EqualTo(Domain.Api.Model.SeatState.Available));
            Assert.That(_gateway.Charges, Is.EqualTo(_gateway.Refunds));
        });
    }

    [Test]
    public async Task Cancel_PaidBeforeSave_DoesNotLoseThePayment()
    {
        var id = await ReserveOneSeat();

        Assert.ThrowsAsync<ConflictException>(() => Interrupted(
            first => first.CancelAsync(id), second => second.PayAsync(id, PaymentMethod.Card)));

        await using var db = _database.CreateContext();
        Assert.Multiple(() =>
        {
            Assert.That(db.Bookings.Single().Status, Is.EqualTo(BookingStatus.Paid));
            Assert.That(SeatState(db, 0), Is.EqualTo(Domain.Api.Model.SeatState.Sold));
        });
    }

    private async Task<Guid> ReserveOneSeat()
        => (await Service().ReserveAsync(_customer.Id, _event.Id, [_event.Seats[0].Id])).Id;

    private SeatState SeatState(AppDbContext db, int index)
        => db.Seats.Single(s => s.Id == _event.Seats[index].Id).State;

    // Runs the second request at the moment the first one is about to save.
    private Task Interrupted(Func<BookingService, Task> first, Func<BookingService, Task> second)
        => first(Service(beforeSave: () => second(Service())));

    // Every service has its own DbContext, like every HTTP request has.
    private BookingService Service(Func<Task>? beforeSave = null)
    {
        var db = _database.CreateContext();
        return new BookingService(
            new CustomerRepository(db), new EventRepository(db), new BookingRepository(db),
            new InterruptedUnitOfWork(new UnitOfWork(db), beforeSave),
            _gateway, new SilentOutput(), new SilentOutput(),
            [new ConcertPolicyFactory(), new ConferencePolicyFactory(), new MatchPolicyFactory()],
            [new NoDiscountStrategy()],
            new FixedTime());
    }

    private sealed class InterruptedUnitOfWork(IUnitOfWork inner, Func<Task>? beforeSave) : IUnitOfWork
    {
        public async Task SaveChangesAsync()
        {
            if (beforeSave != null)
                await beforeSave();
            await inner.SaveChangesAsync();
        }
    }

    private sealed class RecordingGateway : IPaymentGatewayFactory, IPaymentGateway
    {
        public List<string> Charges { get; } = [];
        public List<string> Refunds { get; } = [];

        public IPaymentGateway Create(PaymentMethod method) => this;

        public PaymentResult Pay(decimal amount, string customerEmail)
        {
            Charges.Add("tx-" + (Charges.Count + 1));
            return new PaymentResult(true, Charges[^1]);
        }

        public void Refund(string transactionId, decimal amount) => Refunds.Add(transactionId);
    }

    private sealed class SilentOutput : INotificationSender, IAuditLog
    {
        public void BookingConfirmed(Customer customer, Booking booking) { }
        public void BookingCancelled(Customer customer, Booking booking) { }
        public void Write(string message) { }
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => TestData.Now;
    }
}
