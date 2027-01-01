using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Events;

public sealed class SeatGroupRequest
{
    public SeatCategory Category { get; set; }
    public int Count { get; set; }
    public decimal Price { get; set; }
}
