using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Discounts;

namespace TicketBooking.Tests.Unit.Discounts;

[TestFixture]
public class DiscountStrategyTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static DiscountContext Context(bool isStudent = false, TimeSpan timeToEvent = default, int seatCount = 1)
        => new(new Customer { IsStudent = isStudent }, new Event { Date = Now + timeToEvent }, seatCount, Now);

    [TestCase(true, 20)]
    [TestCase(false, 0)]
    public void Rate_Student_DependsOnCustomer(bool isStudent, int expectedPercent)
    {
        var rate = new StudentDiscountStrategy().Rate(Context(isStudent: isStudent));

        Assert.That(rate, Is.EqualTo(expectedPercent / 100m));
    }

    [TestCase(60 * 24 * 60, 15)]
    [TestCase(30 * 24 * 60 + 1, 15)]
    [TestCase(30 * 24 * 60, 15)]
    [TestCase(30 * 24 * 60 - 1, 0)]
    [TestCase(29 * 24 * 60 + 23 * 60, 0)]
    public void Rate_EarlyBird_AppliesFromExactlyThirtyDays(int minutesToEvent, int expectedPercent)
    {
        var rate = new EarlyBirdDiscountStrategy().Rate(Context(timeToEvent: TimeSpan.FromMinutes(minutesToEvent)));

        Assert.That(rate, Is.EqualTo(expectedPercent / 100m));
    }

    [TestCase(4, 0)]
    [TestCase(5, 10)]
    [TestCase(6, 10)]
    public void Rate_Group_AppliesFromFiveSeats(int seatCount, int expectedPercent)
    {
        var rate = new GroupDiscountStrategy().Rate(Context(seatCount: seatCount));

        Assert.That(rate, Is.EqualTo(expectedPercent / 100m));
    }

    [Test]
    public void Rate_NoDiscount_IsZeroForEveryBooking()
    {
        var context = Context(isStudent: true, timeToEvent: TimeSpan.FromDays(60), seatCount: 10);

        var rate = new NoDiscountStrategy().Rate(context);

        Assert.That(rate, Is.Zero);
    }

    [TestCase(typeof(StudentDiscountStrategy), "Student")]
    [TestCase(typeof(EarlyBirdDiscountStrategy), "EarlyBird")]
    [TestCase(typeof(GroupDiscountStrategy), "Group")]
    [TestCase(typeof(NoDiscountStrategy), "NoDiscount")]
    public void Name_EachStrategy_KeepsV1Name(Type strategyType, string expected)
    {
        var strategy = (IDiscountStrategy)Activator.CreateInstance(strategyType)!;

        Assert.That(strategy.Name, Is.EqualTo(expected));
    }
}
