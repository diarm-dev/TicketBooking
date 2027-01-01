using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Notifications;

// Simulated email: writes the same messages as V1 to the console.
public sealed class ConsoleNotificationSender : INotificationSender
{
    public void BookingConfirmed(Customer customer, Booking booking)
    {
        Send(customer, "booking " + booking.Id + " confirmed, total " + booking.TotalPrice);
    }

    public void BookingCancelled(Customer customer, Booking booking)
    {
        Send(customer, "booking " + booking.Id + " cancelled, refund " + booking.RefundAmount);
    }

    private static void Send(Customer customer, string message)
    {
        Console.WriteLine("[EMAIL] to " + customer.Email + ": " + message);
    }
}
