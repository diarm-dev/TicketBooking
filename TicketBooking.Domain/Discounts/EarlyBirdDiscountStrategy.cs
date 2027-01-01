using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Discounts;

public sealed class EarlyBirdDiscountStrategy : IDiscountStrategy
{
    private const decimal EarlyBirdRate = 0.15m;
    private static readonly TimeSpan MinimumTimeToEvent = TimeSpan.FromDays(30);

    public string Name => "EarlyBird";

    public decimal Rate(DiscountContext context) =>
        context.Event.Date - context.Now >= MinimumTimeToEvent ? EarlyBirdRate : 0m;
}
