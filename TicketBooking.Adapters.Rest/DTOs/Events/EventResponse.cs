using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Events;

public sealed record EventResponse(
    Guid Id,
    string Name,
    DateTime Date,
    string Venue,
    EventType Type,
    IReadOnlyList<SeatResponse> Seats)
{
    public static EventResponse From(Event ev)
        => new(ev.Id, ev.Name, ev.Date, ev.Venue, ev.Type, ev.Seats.Select(SeatResponse.From).ToList());
}
