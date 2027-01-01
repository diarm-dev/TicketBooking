using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Discounts;

public sealed class StudentDiscountStrategy : IDiscountStrategy
{
    private const decimal StudentRate = 0.20m;

    public string Name => "Student";

    public decimal Rate(DiscountContext context) =>
        context.Customer.IsStudent ? StudentRate : 0m;
}
