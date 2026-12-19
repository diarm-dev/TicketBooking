using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface INotificationSender
{
    void BookingConfirmed(Customer customer, Booking booking);
    void BookingCancelled(Customer customer, Booking booking);   // booking.RefundAmount ka shumën
}