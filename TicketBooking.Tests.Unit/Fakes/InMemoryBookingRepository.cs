using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class InMemoryBookingRepository : IBookingRepository
{
    private readonly List<Booking> _items = new();

    public IReadOnlyList<Booking> All => _items;

    public Task AddAsync(Booking booking)
    {
        _items.Add(booking);
        return Task.CompletedTask;
    }

    public Task<Booking?> GetByIdAsync(Guid id)
        => Task.FromResult<Booking?>(_items.FirstOrDefault(b => b.Id == id));
}