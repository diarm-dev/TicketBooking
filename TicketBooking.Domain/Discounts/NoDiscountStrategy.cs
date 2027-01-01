using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Discounts;

// Null object: applies to every booking but never lowers the price.
public sealed class NoDiscountStrategy : IDiscountStrategy
{
    public string Name => "NoDiscount";

    public decimal Rate(DiscountContext context) => 0m;
}
