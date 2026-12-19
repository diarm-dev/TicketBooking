using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface IBookingService
{
    Task<Booking> ReserveAsync(Guid customerId, Guid eventId, IReadOnlyList<Guid> seatIds);
    Task<Booking> PayAsync(Guid bookingId, PaymentMethod method);
    Task<Booking> CancelAsync(Guid bookingId);
    Task<Booking> GetByIdAsync(Guid id);
}