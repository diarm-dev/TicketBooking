using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Discounts;

// Context of the Strategy pattern: tries every strategy and keeps only the highest rate.
public sealed class DiscountCalculator
{
    private readonly IEnumerable<IDiscountStrategy> _strategies;

    public DiscountCalculator(IEnumerable<IDiscountStrategy> strategies)
    {
        _strategies = strategies;
    }

    public (string Name, decimal Rate) ChooseBest(DiscountContext context)
    {
        var bestName = "NoDiscount";
        var bestRate = 0m;
        foreach (var strategy in _strategies)
        {
            var rate = strategy.Rate(context);
            if (rate > bestRate)
            {
                bestRate = rate;
                bestName = strategy.Name;
            }
        }
        return (bestName, bestRate);
    }
}
