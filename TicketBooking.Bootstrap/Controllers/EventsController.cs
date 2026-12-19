using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Bootstrap.Data;
using TicketBooking.Bootstrap.Models;

namespace TicketBooking.Bootstrap.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EventsController(AppDbContext db)
    {
        _db = db;
    }

    public class SeatGroupRequest
    {
        public SeatCategory Category { get; set; }
        public int Count { get; set; }
        public decimal Price { get; set; }
    }

    public class CreateEventRequest
    {
        public string Name { get; set; } = "";
        public DateTime Date { get; set; }
        public string Venue { get; set; } = "";
        public EventType Type { get; set; }
        public List<SeatGroupRequest> Seats { get; set; } = new();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateEventRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Venue))
            return BadRequest(new { error = "name and venue are required" });
        if (request.Seats.Count == 0)
            return BadRequest(new { error = "at least one seat group is required" });

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Date = request.Date,
            Venue = request.Venue,
            Type = request.Type
        };

        int number = 1;
        foreach (var group in request.Seats)
        {
            if (group.Count <= 0 || group.Price < 0)
                return BadRequest(new { error = "seat group count must be > 0 and price >= 0" });

            for (int i = 0; i < group.Count; i++)
            {
                ev.Seats.Add(new Seat
                {
                    Id = Guid.NewGuid(),
                    EventId = ev.Id,
                    Number = number++,
                    Category = group.Category,
                    Price = group.Price,
                    State = SeatState.Available
                });
            }
        }

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = ev.Id }, ev);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var events = await _db.Events.Include(e => e.Seats).ToListAsync();
        return Ok(events);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var ev = await _db.Events.Include(e => e.Seats).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null)
            return NotFound(new { error = "event not found" });
        return Ok(ev);
    }

    [HttpGet("{id}/seats")]
    public async Task<IActionResult> GetAvailableSeats(Guid id)
    {
        var exists = await _db.Events.AnyAsync(e => e.Id == id);
        if (!exists)
            return NotFound(new { error = "event not found" });

        var seats = await _db.Seats
            .Where(s => s.EventId == id && s.State == SeatState.Available)
            .ToListAsync();
        return Ok(seats.OrderBy(s => s.Number).ToList());
    }
}