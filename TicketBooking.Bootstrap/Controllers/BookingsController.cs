using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Bootstrap.Data;
using TicketBooking.Bootstrap.Models;
using TicketBooking.Bootstrap.Services;

namespace TicketBooking.Bootstrap.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController : ControllerBase
{
    private readonly BookingService _service;
    private readonly AppDbContext _db;

    public BookingsController(BookingService service, AppDbContext db)
    {
        _service = service;
        _db = db;
    }

    public class ReserveRequest
    {
        public Guid CustomerId { get; set; }
        public Guid EventId { get; set; }
        public List<Guid> SeatIds { get; set; } = new();
    }

    public class PayRequest
    {
        public PaymentMethod Method { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> Reserve(ReserveRequest request)
    {
        var result = await _service.Reserve(request.CustomerId, request.EventId, request.SeatIds);
        return StatusCode(result.Status, result.Body);
    }

    [HttpPost("{id}/pay")]
    public async Task<IActionResult> Pay(Guid id, PayRequest request)
    {
        var result = await _service.Pay(id, request.Method);
        return StatusCode(result.Status, result.Body);
    }

    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await _service.Cancel(id);
        return StatusCode(result.Status, result.Body);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var booking = await _db.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null)
            return NotFound(new { error = "booking not found" });
        return Ok(booking);
    }
}