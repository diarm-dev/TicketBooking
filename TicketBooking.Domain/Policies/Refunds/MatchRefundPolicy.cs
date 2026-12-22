using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.Refunds;

public sealed class MatchRefundPolicy : IRefundPolicy
{
    public decimal RefundRate(TimeSpan timeToEvent) => 0.00m;
}
