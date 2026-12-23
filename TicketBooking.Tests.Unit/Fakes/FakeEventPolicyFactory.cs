using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class FakeEventPolicyFactory : IEventPolicyFactory
{
    private readonly int _maxSeats;
    private readonly Func<TimeSpan, decimal> _refund;

    public FakeEventPolicyFactory(EventType type, int maxSeats, Func<TimeSpan, decimal> refund)
    {
        Type = type;
        _maxSeats = maxSeats;
        _refund = refund;
    }

    public EventType Type { get; }

    public ISeatLimitPolicy CreateSeatLimitPolicy() => new SeatLimit(_maxSeats);

    public IRefundPolicy CreateRefundPolicy() => new Refund(_refund);

    private class SeatLimit : ISeatLimitPolicy
    {
        public SeatLimit(int maxSeats) => MaxSeats = maxSeats;
        public int MaxSeats { get; }
    }

    private class Refund : IRefundPolicy
    {
        private readonly Func<TimeSpan, decimal> _rate;
        public Refund(Func<TimeSpan, decimal> rate) => _rate = rate;
        public decimal RefundRate(TimeSpan timeToEvent) => _rate(timeToEvent);
    }
}