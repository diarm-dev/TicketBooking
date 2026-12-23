using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class FakeNotificationSender : INotificationSender
{
    public List<Booking> Confirmed { get; } = new();
    public List<Booking> Cancelled { get; } = new();

    public void BookingConfirmed(Customer customer, Booking booking) => Confirmed.Add(booking);

    public void BookingCancelled(Customer customer, Booking booking) => Cancelled.Add(booking);
}