using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Discounts;

public sealed class GroupDiscountStrategy : IDiscountStrategy
{
    private const decimal GroupRate = 0.10m;
    private const int MinimumSeats = 5;

    public string Name => "Group";

    public decimal Rate(DiscountContext context) =>
        context.SeatCount >= MinimumSeats ? GroupRate : 0m;
}
