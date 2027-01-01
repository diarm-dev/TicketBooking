using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Discounts;
using TicketBooking.Domain.Policies.Factories;
using TicketBooking.Domain.Services;
using TicketBooking.Test.Unit.Fakes;
using TicketBooking.Tests.Unit.Fakes;

namespace TicketBooking.Tests.Unit.Discounts;

// Runs the real strategies through BookingService, which picks the highest rate.
[TestFixture]
public class BookingDiscountTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestCase(false, 10, 2, "NoDiscount", 0)]
    [TestCase(true, 10, 2, "Student", 40)]
    [TestCase(false, 30, 2, "EarlyBird", 30)]
    [TestCase(false, 10, 5, "Group", 50)]
    [TestCase(false, 60, 5, "EarlyBird", 75)]
    [TestCase(true, 10, 5, "Student", 100)]
    [TestCase(true, 60, 5, "Student", 100)]
    public async Task ReserveAsync_RealStrategies_AppliesOnlyHighestDiscount(
        bool isStudent, int daysAhead, int seatCount, string expectedName, int expectedAmount)
    {
        var booking = await ReserveAsync(isStudent, daysAhead, seatCount, price: 100m);

        Assert.That(booking.DiscountName, Is.EqualTo(expectedName));
        Assert.That(booking.DiscountAmount, Is.EqualTo((decimal)expectedAmount));
        Assert.That(booking.TotalPrice, Is.EqualTo(seatCount * 100m - expectedAmount));
    }

    [Test]
    public async Task ReserveAsync_DiscountOnHalfCent_RoundsAwayFromZero()
    {
        // 0.30 * 15% = 0.045: away from zero gives 0.05, banker's rounding would give 0.04.
        var booking = await ReserveAsync(isStudent: false, daysAhead: 60, seatCount: 1, price: 0.30m);

        Assert.That(booking.DiscountAmount, Is.EqualTo(0.05m));
        Assert.That(booking.TotalPrice, Is.EqualTo(0.25m));
    }

    private static async Task<Booking> ReserveAsync(bool isStudent, int daysAhead, int seatCount, decimal price)
    {
        var customers = new InMemoryCustomerRepository();
        var events = new InMemoryEventRepository();
        var customer = new Customer { Id = Guid.NewGuid(), Email = "era@test.com", IsStudent = isStudent };
        var ev = new Event { Id = Guid.NewGuid(), Type = EventType.Conference, Date = Now.AddDays(daysAhead) };
        for (var i = 0; i < seatCount; i++)
            ev.Seats.Add(new Seat { Id = Guid.NewGuid(), EventId = ev.Id, Number = i + 1, Price = price });
        await customers.AddAsync(customer);
        await events.AddAsync(ev);

        IDiscountStrategy[] discounts =
        [
            new NoDiscountStrategy(), new GroupDiscountStrategy(),
            new EarlyBirdDiscountStrategy(), new StudentDiscountStrategy()
        ];
        var service = new BookingService(customers, events, new InMemoryBookingRepository(), new FakeUnitOfWork(),
            new FakePaymentGatewayFactory(), new FakeNotificationSender(), new FakeAuditLog(),
            [new ConferencePolicyFactory()], discounts, new FakeClock(Now));

        return await service.ReserveAsync(customer.Id, ev.Id, ev.Seats.Select(s => s.Id).ToList());
    }
}
