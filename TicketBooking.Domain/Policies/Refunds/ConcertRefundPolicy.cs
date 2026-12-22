using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.Refunds;

public sealed class ConcertRefundPolicy : IRefundPolicy
{
    public decimal RefundRate(TimeSpan timeToEvent)
    {
        if (timeToEvent > TimeSpan.FromDays(7))
            return 1.00m;

        return timeToEvent >= TimeSpan.FromDays(2) ? 0.50m : 0.00m;
    }
}
