using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TicketBooking.Adapters.Rest.DTOs.Bookings;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Rest.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;

    public BookingsController(IBookingService bookings)
    {
        _bookings = bookings;
    }

    [HttpPost]
    public async Task<ActionResult<BookingResponse>> Reserve(ReserveBookingRequest request)
    {
        var booking = await _bookings.ReserveAsync(request.CustomerId, request.EventId, request.SeatIds);
        return StatusCode(StatusCodes.Status201Created, BookingResponse.From(booking));
    }

    [HttpPost("{id}/pay")]
    public async Task<ActionResult<BookingResponse>> Pay(Guid id, PayBookingRequest request)
        => Ok(BookingResponse.From(await _bookings.PayAsync(id, request.Method)));

    [HttpPost("{id}/cancel")]
    public async Task<ActionResult<BookingResponse>> Cancel(Guid id)
        => Ok(BookingResponse.From(await _bookings.CancelAsync(id)));

    [HttpGet("{id}")]
    public async Task<ActionResult<BookingResponse>> GetById(Guid id)
        => Ok(BookingResponse.From(await _bookings.GetByIdAsync(id)));
}
