using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Bookings;

// Same field names and order as the V1 response.
public sealed record BookingResponse(
    Guid Id,
    Guid EventId,
    Guid CustomerId,
    IReadOnlyList<BookingItemResponse> Items,
    IReadOnlyList<TicketResponse> Tickets,
    decimal Subtotal,
    string DiscountName,
    decimal DiscountAmount,
    decimal TotalPrice,
    BookingStatus Status,
    PaymentMethod? PaymentMethod,
    string? TransactionId,
    decimal RefundAmount,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? CancelledAt)
{
    public static BookingResponse From(Booking booking) => new(
        booking.Id,
        booking.EventId,
        booking.CustomerId,
        booking.Items.Select(BookingItemResponse.From).ToList(),
        booking.Tickets.Select(TicketResponse.From).ToList(),
        booking.Subtotal,
        booking.DiscountName,
        booking.DiscountAmount,
        booking.TotalPrice,
        booking.Status,
        booking.PaymentMethod,
        booking.TransactionId,
        booking.RefundAmount,
        booking.CreatedAt,
        booking.PaidAt,
        booking.CancelledAt);
}
