using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class InMemoryEventRepository : IEventRepository
{
    private readonly List<Event> _items = new();

    public Task AddAsync(Event ev)
    {
        _items.Add(ev);
        return Task.CompletedTask;
    }

    public Task<Event?> GetByIdAsync(Guid id)
        => Task.FromResult<Event?>(_items.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<Event>> GetAllAsync()
        => Task.FromResult<IReadOnlyList<Event>>(_items.ToList());

    public Task<bool> ExistsAsync(Guid id)
        => Task.FromResult(_items.Any(e => e.Id == id));

    public Task<IReadOnlyList<Seat>> GetAvailableSeatsAsync(Guid eventId)
    {
        var seats = _items.Where(e => e.Id == eventId)
            .SelectMany(e => e.Seats)
            .Where(s => s.State == SeatState.Available)
            .ToList();
        return Task.FromResult<IReadOnlyList<Seat>>(seats);
    }

    public Task<IReadOnlyList<Seat>> GetSeatsByIdsAsync(IEnumerable<Guid> seatIds)
    {
        var ids = seatIds.ToHashSet();
        var seats = _items.SelectMany(e => e.Seats).Where(s => ids.Contains(s.Id)).ToList();
        return Task.FromResult<IReadOnlyList<Seat>>(seats);
    }
}