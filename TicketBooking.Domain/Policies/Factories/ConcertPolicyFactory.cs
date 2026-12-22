using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Policies.Refunds;
using TicketBooking.Domain.Policies.SeatLimits;

namespace TicketBooking.Domain.Policies.Factories;

public sealed class ConcertPolicyFactory : IEventPolicyFactory
{
    public EventType Type => EventType.Concert;

    public ISeatLimitPolicy CreateSeatLimitPolicy() => new ConcertSeatLimitPolicy();

    public IRefundPolicy CreateRefundPolicy() => new ConcertRefundPolicy();
}
