using NUnit.Framework;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Services;
using TicketBooking.Test.Unit.Fakes;
using TicketBooking.Tests.Unit.Fakes;

namespace TicketBooking.Tests.Unit;

[TestFixture]
public class BookingServiceTests
{
    private FakeClock _clock = null!;
    private InMemoryCustomerRepository _customers = null!;
    private InMemoryEventRepository _events = null!;
    private InMemoryBookingRepository _bookings = null!;
    private FakeUnitOfWork _unitOfWork = null!;
    private FakePaymentGatewayFactory _gateways = null!;
    private FakeNotificationSender _notifier = null!;
    private FakeAuditLog _audit = null!;
    private BookingService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new FakeClock(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        _customers = new InMemoryCustomerRepository();
        _events = new InMemoryEventRepository();
        _bookings = new InMemoryBookingRepository();
        _unitOfWork = new FakeUnitOfWork();
        _gateways = new FakePaymentGatewayFactory();
        _notifier = new FakeNotificationSender();
        _audit = new FakeAuditLog();

        var policies = new IEventPolicyFactory[]
        {
            new FakeEventPolicyFactory(EventType.Concert, 6, _ => 1m),
            new FakeEventPolicyFactory(EventType.Conference, 10, _ => 1m),
            new FakeEventPolicyFactory(EventType.Match, 4, _ => 0m)
        };

        var discounts = new IDiscountStrategy[]
        {
            new FakeDiscountStrategy("EarlyBird", _ => 0.15m),
            new FakeDiscountStrategy("Student", ctx => ctx.Customer.IsStudent ? 0.20m : 0m)
        };

        _service = new BookingService(_customers, _events, _bookings, _unitOfWork, _gateways,
            _notifier, _audit, policies, discounts, _clock);
    }

    private async Task<(Customer Customer, Event Event)> ArrangeAsync(
        EventType type = EventType.Concert, int seatCount = 10, bool student = false, int daysAhead = 60)
    {
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            FullName = "Era Test",
            Email = "era@test.com",
            IsStudent = student
        };

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = "Test event",
            Venue = "Test venue",
            Type = type,
            Date = _clock.GetUtcNow().UtcDateTime.AddDays(daysAhead)
        };

        for (var i = 0; i < seatCount; i++)
        {
            ev.Seats.Add(new Seat
            {
                Id = Guid.NewGuid(),
                EventId = ev.Id,
                Category = SeatCategory.Standard,
                Price = 50m,
                State = SeatState.Available
            });
        }

        await _customers.AddAsync(customer);
        await _events.AddAsync(ev);
        return (customer, ev);
    }

    [Test]
    public async Task ReserveAsync_StudentAndEarlyBird_AppliesOnlyLargestDiscount()
    {
        var (customer, ev) = await ArrangeAsync(student: true);
        var seatIds = ev.Seats.Take(2).Select(s => s.Id).ToList();

        var booking = await _service.ReserveAsync(customer.Id, ev.Id, seatIds);

        Assert.That(booking.Subtotal, Is.EqualTo(100m));
        Assert.That(booking.DiscountName, Is.EqualTo("Student"));
        Assert.That(booking.DiscountAmount, Is.EqualTo(20m));
        Assert.That(booking.TotalPrice, Is.EqualTo(80m));
        Assert.That(booking.Status, Is.EqualTo(BookingStatus.Pending));
    }

    [Test]
    public async Task ReserveAsync_SeatAlreadyReserved_ThrowsConflict()
    {
        var (customer, ev) = await ArrangeAsync();
        var seat = ev.Seats.First();
        seat.State = SeatState.Reserved;

        Assert.ThrowsAsync<ConflictException>(
            () => _service.ReserveAsync(customer.Id, ev.Id, new[] { seat.Id }));
    }

    [Test]
    public async Task ReserveAsync_MoreSeatsThanMatchLimit_ThrowsConflict()
    {
        var (customer, ev) = await ArrangeAsync(type: EventType.Match);
        var seatIds = ev.Seats.Take(5).Select(s => s.Id).ToList();

        Assert.ThrowsAsync<ConflictException>(
            () => _service.ReserveAsync(customer.Id, ev.Id, seatIds));
    }

    [Test]
    public async Task ReserveAsync_UnknownEventType_UsesMatchLimit()
    {
        var (customer, ev) = await ArrangeAsync(type: (EventType)999);
        var seatIds = ev.Seats.Take(5).Select(s => s.Id).ToList();

        Assert.ThrowsAsync<ConflictException>(
            () => _service.ReserveAsync(customer.Id, ev.Id, seatIds));

        var booking = await _service.ReserveAsync(customer.Id, ev.Id, seatIds.Take(4).ToList());
        Assert.That(booking.Items.Count, Is.EqualTo(4));
    }











    private async Task<(Customer Customer, Event Event, Booking Booking)> ReserveBookingAsync(
    EventType type = EventType.Concert, int seatCount = 2)
    {
        var (customer, ev) = await ArrangeAsync(type);
        var seatIds = ev.Seats.Take(seatCount).Select(s => s.Id).ToList();
        var booking = await _service.ReserveAsync(customer.Id, ev.Id, seatIds);
        return (customer, ev, booking);
    }

    // ---------------- PayAsync ----------------

    [Test]
    public async Task PayAsync_Success_MarksPaidSellsSeatsIssuesTicketsAndNotifiesOnce()
    {
        var (_, ev, booking) = await ReserveBookingAsync();

        var result = await _service.PayAsync(booking.Id, PaymentMethod.Card);

        Assert.That(result.Status, Is.EqualTo(BookingStatus.Paid));
        Assert.That(result.TransactionId, Is.EqualTo("TX-FAKE"));
        Assert.That(result.Tickets.Count, Is.EqualTo(2));
        Assert.That(ev.Seats.Count(s => s.State == SeatState.Sold), Is.EqualTo(2));
        Assert.That(_notifier.Confirmed.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task PayAsync_PaymentFails_ThrowsAndBookingStaysPending()
    {
        var (_, _, booking) = await ReserveBookingAsync();
        _gateways.Gateway.ShouldSucceed = false;

        Assert.ThrowsAsync<PaymentFailedException>(
            () => _service.PayAsync(booking.Id, PaymentMethod.Card));

        Assert.That(booking.Status, Is.EqualTo(BookingStatus.Pending));
        Assert.That(_notifier.Confirmed, Is.Empty);
    }

    [Test]
    public async Task PayAsync_AlreadyPaid_ThrowsConflict()
    {
        var (_, _, booking) = await ReserveBookingAsync();
        await _service.PayAsync(booking.Id, PaymentMethod.Card);

        Assert.ThrowsAsync<ConflictException>(
            () => _service.PayAsync(booking.Id, PaymentMethod.Card));
    }

    // ---------------- CancelAsync ----------------

    [Test]
    public async Task CancelAsync_PendingBooking_ReleasesSeatsWithoutRefund()
    {
        var (_, ev, booking) = await ReserveBookingAsync();

        var result = await _service.CancelAsync(booking.Id);

        Assert.That(result.Status, Is.EqualTo(BookingStatus.Cancelled));
        Assert.That(ev.Seats.All(s => s.State == SeatState.Available), Is.True);
        Assert.That(_gateways.Gateway.RefundCalls, Is.EqualTo(0));
        Assert.That(_notifier.Cancelled, Is.Empty);
    }

    [Test]
    public async Task CancelAsync_PaidConcert_RefundsOnceAndNotifies()
    {
        var (_, ev, booking) = await ReserveBookingAsync();
        await _service.PayAsync(booking.Id, PaymentMethod.Card);

        var result = await _service.CancelAsync(booking.Id);

        Assert.That(result.RefundAmount, Is.EqualTo(booking.TotalPrice));
        Assert.That(_gateways.Gateway.RefundCalls, Is.EqualTo(1));
        Assert.That(ev.Seats.All(s => s.State == SeatState.Available), Is.True);
        Assert.That(_notifier.Cancelled.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task CancelAsync_PaidMatch_NoRefundButSeatsReleased()
    {
        var (_, ev, booking) = await ReserveBookingAsync(EventType.Match);
        await _service.PayAsync(booking.Id, PaymentMethod.Card);

        var result = await _service.CancelAsync(booking.Id);

        Assert.That(result.RefundAmount, Is.EqualTo(0m));
        Assert.That(_gateways.Gateway.RefundCalls, Is.EqualTo(0));
        Assert.That(ev.Seats.All(s => s.State == SeatState.Available), Is.True);
    }

    [Test]
    public async Task CancelAsync_PaidUnknownEventType_NoRefundLikeMatch()
    {
        var (_, ev, booking) = await ReserveBookingAsync((EventType)999);
        await _service.PayAsync(booking.Id, PaymentMethod.Card);

        var result = await _service.CancelAsync(booking.Id);

        Assert.That(result.RefundAmount, Is.EqualTo(0m));
        Assert.That(_gateways.Gateway.RefundCalls, Is.EqualTo(0));
        Assert.That(ev.Seats.All(s => s.State == SeatState.Available), Is.True);
    }

    [Test]
    public async Task CancelAsync_AlreadyCancelled_ThrowsConflict()
    {
        var (_, _, booking) = await ReserveBookingAsync();
        await _service.CancelAsync(booking.Id);

        Assert.ThrowsAsync<ConflictException>(
            () => _service.CancelAsync(booking.Id));
    }
}