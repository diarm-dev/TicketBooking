using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Events;

public sealed record SeatResponse(
    Guid Id,
    Guid EventId,
    int Number,
    SeatCategory Category,
    decimal Price,
    SeatState State)
{
    public static SeatResponse From(Seat seat)
        => new(seat.Id, seat.EventId, seat.Number, seat.Category, seat.Price, seat.State);
}
