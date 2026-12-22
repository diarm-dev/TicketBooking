using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.SeatLimits;

public sealed class ConcertSeatLimitPolicy : ISeatLimitPolicy
{
    public int MaxSeats => 6;
}
