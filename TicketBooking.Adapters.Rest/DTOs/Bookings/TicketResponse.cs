using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Bookings;

public sealed record TicketResponse(Guid Id, Guid BookingId, Guid SeatId, string Code)
{
    public static TicketResponse From(Ticket ticket)
        => new(ticket.Id, ticket.BookingId, ticket.SeatId, ticket.Code);
}
