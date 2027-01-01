using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Policies.Factories;
using TicketBooking.Domain.Policies.Refunds;
using TicketBooking.Domain.Policies.SeatLimits;

namespace TicketBooking.Tests.Unit.Policies;

[TestFixture]
public class EventPolicyTests
{
    private static readonly EventPolicyFactoryResolver Resolver = new(
        [new MatchPolicyFactory(), new ConcertPolicyFactory(), new ConferencePolicyFactory()]);

    [TestCase(EventType.Concert, 6)]
    [TestCase(EventType.Conference, 10)]
    [TestCase(EventType.Match, 4)]
    public void MaxSeats_ForEventType_ReturnsBookingLimit(EventType type, int expected)
    {
        IEventPolicyFactory factory = Resolver.Resolve(type);

        var policy = factory.CreateSeatLimitPolicy();

        Assert.That(policy.MaxSeats, Is.EqualTo(expected));
    }

    [TestCase(10, 0, 100)]
    [TestCase(7, 1, 100)]
    [TestCase(7, 0, 50)]
    [TestCase(5, 0, 50)]
    [TestCase(2, 0, 50)]
    [TestCase(2, -1, 0)]
    [TestCase(1, 0, 0)]
    public void RefundRate_Concert_ReturnsExpectedRate(int days, int minutes, int percent)
    {
        var policy = new ConcertRefundPolicy();
        var remaining = TimeSpan.FromDays(days) + TimeSpan.FromMinutes(minutes);

        var rate = policy.RefundRate(remaining);

        Assert.That(rate, Is.EqualTo(percent / 100m));
    }

    [TestCase(10, 0, 100)]
    [TestCase(2, 0, 100)]
    [TestCase(2, -1, 0)]
    [TestCase(1, 0, 0)]
    public void RefundRate_Conference_ReturnsExpectedRate(int days, int minutes, int percent)
    {
        var policy = new ConferenceRefundPolicy();
        var remaining = TimeSpan.FromDays(days) + TimeSpan.FromMinutes(minutes);

        var rate = policy.RefundRate(remaining);

        Assert.That(rate, Is.EqualTo(percent / 100m));
    }

    [TestCase(30)]
    [TestCase(7)]
    [TestCase(2)]
    [TestCase(1)]
    [TestCase(0)]
    [TestCase(-1)]
    public void RefundRate_Match_AlwaysReturnsZero(int days)
    {
        var policy = new MatchRefundPolicy();

        var rate = policy.RefundRate(TimeSpan.FromDays(days));

        Assert.That(rate, Is.Zero);
    }

    [TestCase(EventType.Concert, typeof(ConcertPolicyFactory), typeof(ConcertSeatLimitPolicy), typeof(ConcertRefundPolicy))]
    [TestCase(EventType.Conference, typeof(ConferencePolicyFactory), typeof(ConferenceSeatLimitPolicy), typeof(ConferenceRefundPolicy))]
    [TestCase(EventType.Match, typeof(MatchPolicyFactory), typeof(MatchSeatLimitPolicy), typeof(MatchRefundPolicy))]
    public void Resolve_KnownEvent_CreatesMatchingFamily(EventType type, Type factoryType, Type limitType, Type refundType)
    {
        var factory = Resolver.Resolve(type);

        var limit = factory.CreateSeatLimitPolicy();
        var refund = factory.CreateRefundPolicy();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factory, Is.TypeOf(factoryType));
            Assert.That(limit, Is.TypeOf(limitType));
            Assert.That(refund, Is.TypeOf(refundType));
        }
    }

    [Test]
    public void Resolve_UnknownEvent_PreservesOriginalDefaults()
    {
        var factory = Resolver.Resolve((EventType)999);

        var limit = factory.CreateSeatLimitPolicy().MaxSeats;
        var rate = factory.CreateRefundPolicy().RefundRate(TimeSpan.FromDays(10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(limit, Is.EqualTo(4));
            Assert.That(rate, Is.Zero);
        }
    }
}
