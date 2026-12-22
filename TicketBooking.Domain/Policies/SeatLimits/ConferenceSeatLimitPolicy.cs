using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.SeatLimits;

public sealed class ConferenceSeatLimitPolicy : ISeatLimitPolicy
{
    public int MaxSeats => 10;
}
