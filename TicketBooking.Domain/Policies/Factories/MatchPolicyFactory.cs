using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Policies.Refunds;
using TicketBooking.Domain.Policies.SeatLimits;

namespace TicketBooking.Domain.Policies.Factories;

public sealed class MatchPolicyFactory : IEventPolicyFactory
{
    public EventType Type => EventType.Match;

    public ISeatLimitPolicy CreateSeatLimitPolicy() => new MatchSeatLimitPolicy();

    public IRefundPolicy CreateRefundPolicy() => new MatchRefundPolicy();
}
