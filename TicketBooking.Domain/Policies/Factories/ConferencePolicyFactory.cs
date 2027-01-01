using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Policies.Refunds;
using TicketBooking.Domain.Policies.SeatLimits;

namespace TicketBooking.Domain.Policies.Factories;

public sealed class ConferencePolicyFactory : IEventPolicyFactory
{
    public EventType Type => EventType.Conference;

    public ISeatLimitPolicy CreateSeatLimitPolicy() => new ConferenceSeatLimitPolicy();

    public IRefundPolicy CreateRefundPolicy() => new ConferenceRefundPolicy();
}
