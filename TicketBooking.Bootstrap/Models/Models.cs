namespace TicketBooking.Bootstrap.Models;

public enum EventType { Concert, Conference, Match }
public enum SeatCategory { Standard, VIP }
public enum SeatState { Available, Reserved, Sold }
public enum PaymentMethod { Card, PayPal, Cash }

public class Event
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime Date { get; set; }
    public string Venue { get; set; } = "";
    public EventType Type { get; set; }
    public List<Seat> Seats { get; set; } = new();
}

public class Seat
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public int Number { get; set; }
    public SeatCategory Category { get; set; }
    public decimal Price { get; set; }
    public SeatState State { get; set; }
}

public class Customer
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public bool IsStudent { get; set; }
}

public class Booking
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid CustomerId { get; set; }
    public List<BookingItem> Items { get; set; } = new();
    public List<Ticket> Tickets { get; set; } = new();
    public decimal Subtotal { get; set; }
    public string DiscountName { get; set; } = "NoDiscount";
    public decimal DiscountAmount { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Pending";
    public PaymentMethod? PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public decimal RefundAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}

public class BookingItem
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid SeatId { get; set; }
    public decimal Price { get; set; }
}

public class Ticket
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid SeatId { get; set; }
    public string Code { get; set; } = "";
}