using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.SeatLimits;

public sealed class MatchSeatLimitPolicy : ISeatLimitPolicy
{
    public int MaxSeats => 4;
}
