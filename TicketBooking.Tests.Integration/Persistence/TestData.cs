using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Tests.Integration.Persistence;

public static class TestData
{
    public static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static Customer Customer(string email = "era@test.com") => new()
    {
        Id = Guid.NewGuid(),
        FullName = "Era Test",
        Email = email,
        Phone = "044111222",
        IsStudent = true
    };

    public static Event EventWithSeats(int seatCount = 3)
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = "Test event",
            Venue = "Test hall",
            Date = Now.AddDays(60),
            Type = EventType.Conference
        };
        for (var number = 1; number <= seatCount; number++)
        {
            ev.Seats.Add(new Seat
            {
                Id = Guid.NewGuid(),
                EventId = ev.Id,
                Number = number,
                Category = SeatCategory.VIP,
                Price = 49.99m
            });
        }
        return ev;
    }

    public static Booking PendingBooking(Customer customer, Event ev)
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            EventId = ev.Id,
            Subtotal = 49.99m,
            DiscountName = "Student",
            DiscountAmount = 10.00m,
            TotalPrice = 39.99m,
            CreatedAt = Now
        };
        booking.Items.Add(new BookingItem
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            SeatId = ev.Seats[0].Id,
            Price = 49.99m
        });
        return booking;
    }
}
