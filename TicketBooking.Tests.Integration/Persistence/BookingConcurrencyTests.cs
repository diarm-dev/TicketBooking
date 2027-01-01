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
    private RecordingOutput _output = null!;
    private Customer _customer = null!;
    private Event _event = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new SqliteTestDatabase();
        _gateway = new RecordingGateway();
        _output = new RecordingOutput();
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
    public async Task Pay_PaidBeforeClaim_ChargesOnce()
    {
        var id = await ReserveOneSeat();

        Assert.ThrowsAsync<ConflictException>(() => Interrupted(
            first => first.PayAsync(id, PaymentMethod.Card), second => second.PayAsync(id, PaymentMethod.PayPal)));

        AssertPaidOnce();
    }

    [Test]
    public async Task Pay_AnotherPaymentOrCancellationWhileCharging_IsRejected()
    {
        var id = await ReserveOneSeat();
        _gateway.DuringPay = () =>
        {
            Assert.ThrowsAsync<ConflictException>(() => Service().PayAsync(id, PaymentMethod.Card));
            Assert.ThrowsAsync<ConflictException>(() => Service().CancelAsync(id));
        };

        await Service().PayAsync(id, PaymentMethod.Card);

        AssertPaidOnce();
    }

    [Test]
    public async Task Pay_CancelledBeforeClaim_ChargesNothingAndLeavesTheSeatFree()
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
            Assert.That(_gateway.Charges, Is.Empty);
            Assert.That(_gateway.Refunds, Is.Empty);
        });
    }

    // The seat is Reserved again when the late request saves, so only the booking itself shows that the request is stale.
    [TestCase(true)]
    [TestCase(false)]
    public async Task LateRequest_SeatAlreadyGivenToAnotherBooking_DoesNotTouchTheSeat(bool lateCancel)
    {
        var id = await ReserveOneSeat();
        Guid newOwner = default;

        Assert.ThrowsAsync<ConflictException>(() => Interrupted(
            late => lateCancel ? late.CancelAsync(id) : late.PayAsync(id, PaymentMethod.Card),
            async other =>
            {
                await other.CancelAsync(id);
                newOwner = await ReserveOneSeat();
            }));

        await using var db = _database.CreateContext();
        Assert.Multiple(() =>
        {
            Assert.That(SeatState(db, 0), Is.EqualTo(Domain.Api.Model.SeatState.Reserved));
            Assert.That(db.Bookings.Single(b => b.Id == newOwner).Status, Is.EqualTo(BookingStatus.Pending));
            Assert.That(db.Bookings.Single(b => b.Id == id).Status, Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(_gateway.Charges, Is.Empty);
            Assert.That(_gateway.Refunds, Is.Empty);
        });
    }

    [Test]
    public async Task Pay_Declined_ReleasesTheClaimSoThePaymentCanBeRetried()
    {
        var id = await ReserveOneSeat();
        _gateway.Declines = true;
        Assert.ThrowsAsync<PaymentFailedException>(() => Service().PayAsync(id, PaymentMethod.Card));
        AssertPendingWithoutTickets(claimed: false);

        _gateway.Declines = false;
        await Service().PayAsync(id, PaymentMethod.Card);

        AssertPaidOnce();
    }

    [Test]
    public async Task Pay_SaveFailsAfterTheCharge_ReturnsTheMoneyAndAllowsARetry()
    {
        var id = await ReserveOneSeat();

        Assert.ThrowsAsync<IOException>(() => Service(failingSaves: [2]).PayAsync(id, PaymentMethod.Card));

        Assert.That(_gateway.Refunds, Is.EqualTo(_gateway.Charges));
        AssertPendingWithoutTickets(claimed: false);
        await Service().PayAsync(id, PaymentMethod.Card);
        Assert.That(_gateway.Charges, Has.Count.EqualTo(2));
        Assert.That(_gateway.Refunds, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Pay_DatabaseStaysDownAfterTheCharge_ReturnsTheMoneyAndBlocksASecondCharge()
    {
        var id = await ReserveOneSeat();

        Assert.ThrowsAsync<IOException>(() => Service(failingSaves: [2, 3]).PayAsync(id, PaymentMethod.Card));

        AssertPendingWithoutTickets(claimed: true);
        Assert.ThrowsAsync<ConflictException>(() => Service().PayAsync(id, PaymentMethod.Card));
        Assert.That(_gateway.Charges, Has.Count.EqualTo(1));
        Assert.That(_gateway.Refunds, Has.Count.EqualTo(1));
    }

    // Same database state as after a crash between the claim and the answer: nobody knows if the money was taken.
    [Test]
    public async Task Pay_UnknownGatewayResult_IsNotChargedAgainOrCancelled()
    {
        var id = await ReserveOneSeat();
        _gateway.DuringPay = () => throw new TimeoutException();
        Assert.ThrowsAsync<TimeoutException>(() => Service().PayAsync(id, PaymentMethod.Card));

        Assert.ThrowsAsync<ConflictException>(() => Service().PayAsync(id, PaymentMethod.Card));
        Assert.ThrowsAsync<ConflictException>(() => Service().CancelAsync(id));

        AssertPendingWithoutTickets(claimed: true);
        Assert.That(_gateway.Charges, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Cancel_SaveFails_RefundsNothingAndCanBeRetried()
    {
        var id = await ReserveOneSeat();
        await Service().PayAsync(id, PaymentMethod.Card);

        Assert.ThrowsAsync<IOException>(() => Service(failingSaves: [1]).CancelAsync(id));
        Assert.That(_gateway.Refunds, Is.Empty);

        await Service().CancelAsync(id);
        Assert.That(_gateway.Refunds, Has.Count.EqualTo(1));
    }

    // Known limitation: the refund is not repeated. The audit entry is what an operator can act on.
    [Test]
    public async Task Cancel_RefundFails_IsAuditedAndNotRepeated()
    {
        var id = await ReserveOneSeat();
        await Service().PayAsync(id, PaymentMethod.Card);
        _gateway.RefundThrows = true;

        Assert.ThrowsAsync<TimeoutException>(() => Service().CancelAsync(id));
        Assert.ThrowsAsync<ConflictException>(() => Service().CancelAsync(id));

        await using var db = _database.CreateContext();
        Assert.That(db.Bookings.Single().Status, Is.EqualTo(BookingStatus.Cancelled));
        Assert.That(_gateway.Refunds, Has.Count.EqualTo(1));
        Assert.That(_output.Messages, Has.One.Contains("Refund failed for booking " + id));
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
            Assert.That(_gateway.Refunds, Is.Empty);
        });
    }

    private void AssertPaidOnce()
    {
        using var db = _database.CreateContext();
        var booking = db.Bookings.Include(b => b.Tickets).Single();
        Assert.Multiple(() =>
        {
            Assert.That(booking.Status, Is.EqualTo(BookingStatus.Paid));
            Assert.That(booking.Tickets, Has.Count.EqualTo(1));
            Assert.That(SeatState(db, 0), Is.EqualTo(Domain.Api.Model.SeatState.Sold));
            Assert.That(_gateway.Charges, Is.EqualTo(new[] { booking.TransactionId }));
            Assert.That(_gateway.Refunds, Is.Empty);
        });
    }

    private void AssertPendingWithoutTickets(bool claimed)
    {
        using var db = _database.CreateContext();
        var booking = db.Bookings.Include(b => b.Tickets).Single();
        Assert.Multiple(() =>
        {
            Assert.That(booking.Status, Is.EqualTo(BookingStatus.Pending));
            Assert.That(booking.PaymentMethod, claimed ? Is.Not.Null : Is.Null);
            Assert.That(booking.TransactionId, Is.Null);
            Assert.That(booking.Tickets, Is.Empty);
            Assert.That(SeatState(db, 0), Is.EqualTo(Domain.Api.Model.SeatState.Reserved));
        });
    }

    private async Task<Guid> ReserveOneSeat()
        => (await Service().ReserveAsync(_customer.Id, _event.Id, [_event.Seats[0].Id])).Id;

    private SeatState SeatState(AppDbContext db, int index)
        => db.Seats.Single(s => s.Id == _event.Seats[index].Id).State;

    // Runs the second request at the moment the first one is about to save for the first time.
    private Task Interrupted(Func<BookingService, Task> first, Func<BookingService, Task> second)
        => first(Service(beforeSave: () => second(Service())));

    // Every service has its own DbContext, like every HTTP request has.
    private BookingService Service(Func<Task>? beforeSave = null, int[]? failingSaves = null)
    {
        var db = _database.CreateContext();
        return new BookingService(
            new CustomerRepository(db), new EventRepository(db), new BookingRepository(db),
            new InterruptedUnitOfWork(new UnitOfWork(db), beforeSave, failingSaves ?? []),
            _gateway, _output, _output,
            [new ConcertPolicyFactory(), new ConferencePolicyFactory(), new MatchPolicyFactory()],
            [new NoDiscountStrategy()],
            new FixedTime());
    }

    private sealed class InterruptedUnitOfWork(IUnitOfWork inner, Func<Task>? beforeSave, int[] failingSaves) : IUnitOfWork
    {
        private int _saves;

        public async Task SaveChangesAsync()
        {
            _saves++;
            if (_saves == 1 && beforeSave != null)
                await beforeSave();
            if (failingSaves.Contains(_saves))
                throw new IOException("disk full");
            await inner.SaveChangesAsync();
        }
    }

    private sealed class RecordingGateway : IPaymentGatewayFactory, IPaymentGateway
    {
        public List<string> Charges { get; } = [];
        public List<string> Refunds { get; } = [];
        public Action? DuringPay { get; set; }
        public bool Declines { get; set; }
        public bool RefundThrows { get; set; }

        public IPaymentGateway Create(PaymentMethod method) => this;

        public PaymentResult Pay(decimal amount, string customerEmail)
        {
            if (Declines)
                return new PaymentResult(false, null);
            Charges.Add("tx-" + (Charges.Count + 1));
            var duringPay = DuringPay;
            DuringPay = null;
            duringPay?.Invoke();
            return new PaymentResult(true, Charges[^1]);
        }

        public void Refund(string transactionId, decimal amount)
        {
            Refunds.Add(transactionId);
            if (RefundThrows)
                throw new TimeoutException();
        }
    }

    private sealed class RecordingOutput : INotificationSender, IAuditLog
    {
        public List<string> Messages { get; } = [];

        public void BookingConfirmed(Customer customer, Booking booking) { }
        public void BookingCancelled(Customer customer, Booking booking) { }
        public void Write(string message) => Messages.Add(message);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => TestData.Now;
    }
}
