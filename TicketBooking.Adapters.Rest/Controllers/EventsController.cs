using Microsoft.AspNetCore.Mvc;
using TicketBooking.Adapters.Rest.DTOs.Events;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Rest.Controllers;

[ApiController]
[Route("api/events")]
public sealed class EventsController : ControllerBase
{
    private readonly IEventService _events;

    public EventsController(IEventService events)
    {
        _events = events;
    }

    [HttpPost]
    public async Task<ActionResult<EventResponse>> Create(CreateEventRequest request)
    {
        var ev = await _events.CreateAsync(request.ToCommand());
        return CreatedAtAction(nameof(GetById), new { id = ev.Id }, EventResponse.From(ev));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventResponse>>> GetAll()
    {
        var events = await _events.GetAllAsync();
        return Ok(events.Select(EventResponse.From));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<EventResponse>> GetById(Guid id)
        => Ok(EventResponse.From(await _events.GetByIdAsync(id)));

    [HttpGet("{id}/seats")]
    public async Task<ActionResult<IEnumerable<SeatResponse>>> GetAvailableSeats(Guid id)
    {
        var seats = await _events.GetAvailableSeatsAsync(id);
        return Ok(seats.Select(SeatResponse.From));
    }
}
