using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.Refunds;

public sealed class ConferenceRefundPolicy : IRefundPolicy
{
    public decimal RefundRate(TimeSpan timeToEvent) =>
        timeToEvent >= TimeSpan.FromDays(2) ? 1.00m : 0.00m;
}
