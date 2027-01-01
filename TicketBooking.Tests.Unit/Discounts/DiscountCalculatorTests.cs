using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Discounts;

namespace TicketBooking.Tests.Unit.Discounts;

[TestFixture]
public class DiscountCalculatorTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestCase(true, 30, 5, "Student", 0.20)]
    [TestCase(false, 30, 5, "EarlyBird", 0.15)]
    [TestCase(false, 29, 5, "Group", 0.10)]
    [TestCase(false, 29, 4, "NoDiscount", 0.0)]
    public void ChooseBest_SeveralStrategies_ReturnsOnlyTheHighestRate(
        bool isStudent, int daysToEvent, int seatCount, string expectedName, decimal expectedRate)
    {
        IDiscountStrategy[] strategies =
            [new GroupDiscountStrategy(), new EarlyBirdDiscountStrategy(), new StudentDiscountStrategy(), new NoDiscountStrategy()];
        var context = new DiscountContext(
            new Customer { IsStudent = isStudent }, new Event { Date = Now.AddDays(daysToEvent) }, seatCount, Now);

        var best = new DiscountCalculator(strategies).ChooseBest(context);

        Assert.That(best, Is.EqualTo((expectedName, expectedRate)));
    }

    [Test]
    public void ChooseBest_NoStrategies_ReturnsNoDiscount()
    {
        var context = new DiscountContext(new Customer(), new Event { Date = Now }, 1, Now);

        var best = new DiscountCalculator([]).ChooseBest(context);

        Assert.That(best, Is.EqualTo(("NoDiscount", 0m)));
    }
}
