namespace TicketBooking.Domain.Api.Ports;

public interface ISeatLimitPolicy
{
    int MaxSeats { get; }    // Concert 6, Conference 10, Match 4
}