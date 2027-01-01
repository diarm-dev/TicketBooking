using Microsoft.EntityFrameworkCore;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Persistence.Repositories;

public sealed class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;

    public BookingRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Booking booking) => await _db.Bookings.AddAsync(booking);

    public async Task<Booking?> GetByIdAsync(Guid id)
        => await _db.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .FirstOrDefaultAsync(b => b.Id == id);
}
