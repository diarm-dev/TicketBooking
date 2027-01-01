using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Bookings;

public sealed class PayBookingRequest
{
    public PaymentMethod Method { get; set; }
}
