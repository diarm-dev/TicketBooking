using System.ComponentModel.DataAnnotations;
using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Events;

public sealed class CreateEventRequest
{
    [Required]
    public string Name { get; set; } = "";
    public DateTime Date { get; set; }
    [Required]
    public string Venue { get; set; } = "";
    public EventType Type { get; set; }
    public List<SeatGroupRequest> Seats { get; set; } = new();

    public CreateEventCommand ToCommand() => new(
        Name, Date, Venue, Type,
        Seats.Select(s => new SeatGroupCommand(s.Category, s.Count, s.Price)).ToList());
}
