using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Bookings;

public sealed record BookingItemResponse(Guid Id, Guid BookingId, Guid SeatId, decimal Price)
{
    public static BookingItemResponse From(BookingItem item)
        => new(item.Id, item.BookingId, item.SeatId, item.Price);
}
