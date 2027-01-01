using Microsoft.EntityFrameworkCore;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Persistence.Repositories;

public sealed class EventRepository : IEventRepository
{
    private readonly AppDbContext _db;

    public EventRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Event ev) => await _db.Events.AddAsync(ev);

    // Tracked on purpose: the services change seat states and save through IUnitOfWork.
    public async Task<Event?> GetByIdAsync(Guid id)
        => await _db.Events.Include(e => e.Seats).FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IReadOnlyList<Event>> GetAllAsync()
        => await _db.Events.AsNoTracking().Include(e => e.Seats).ToListAsync();

    public async Task<bool> ExistsAsync(Guid id)
        => await _db.Events.AnyAsync(e => e.Id == id);

    public async Task<IReadOnlyList<Seat>> GetAvailableSeatsAsync(Guid eventId)
        => await _db.Seats.AsNoTracking()
            .Where(s => s.EventId == eventId && s.State == SeatState.Available)
            .ToListAsync();

    public async Task<IReadOnlyList<Seat>> GetSeatsByIdsAsync(IEnumerable<Guid> seatIds)
    {
        var ids = seatIds.ToList();
        return await _db.Seats.Where(s => ids.Contains(s.Id)).ToListAsync();
    }
}
