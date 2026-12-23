using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class FakeDiscountStrategy : IDiscountStrategy
{
    private readonly Func<DiscountContext, decimal> _rate;

    public FakeDiscountStrategy(string name, Func<DiscountContext, decimal> rate)
    {
        Name = name;
        _rate = rate;
    }

    public string Name { get; }

    public decimal Rate(DiscountContext context) => _rate(context);
}