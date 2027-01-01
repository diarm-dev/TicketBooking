using TicketBooking.Adapters.Infrastructure.Notifications;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Tests.Unit.Notifications;

[TestFixture]
[NonParallelizable]
public class ConsoleNotificationSenderTests
{
    private static readonly Customer Customer = new() { Email = "era@test.com" };

    private static readonly Booking Booking = new()
    {
        Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        TotalPrice = 160m,
        RefundAmount = 80m
    };

    [Test]
    public void BookingConfirmed_PaidBooking_WritesEmailWithTotal()
    {
        using var console = new ConsoleCapture();

        new ConsoleNotificationSender().BookingConfirmed(Customer, Booking);

        Assert.That(console.Text, Is.EqualTo(
            "[EMAIL] to era@test.com: booking 11111111-1111-1111-1111-111111111111 confirmed, total 160" + Environment.NewLine));
    }

    [Test]
    public void BookingCancelled_RefundedBooking_WritesEmailWithRefund()
    {
        using var console = new ConsoleCapture();

        new ConsoleNotificationSender().BookingCancelled(Customer, Booking);

        Assert.That(console.Text, Is.EqualTo(
            "[EMAIL] to era@test.com: booking 11111111-1111-1111-1111-111111111111 cancelled, refund 80" + Environment.NewLine));
    }
}
