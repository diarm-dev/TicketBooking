namespace TicketBooking.Adapters.Rest.DTOs.Bookings;

public sealed class ReserveBookingRequest
{
    public Guid CustomerId { get; set; }
    public Guid EventId { get; set; }
    public List<Guid> SeatIds { get; set; } = new();
}
