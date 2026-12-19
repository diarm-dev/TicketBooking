using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface IEventRepository
{
    Task AddAsync(Event ev);
    Task<Event?> GetByIdAsync(Guid id);                 
    Task<IReadOnlyList<Event>> GetAllAsync();        
    Task<bool> ExistsAsync(Guid id);
    Task<IReadOnlyList<Seat>> GetAvailableSeatsAsync(Guid eventId);
    Task<IReadOnlyList<Seat>> GetSeatsByIdsAsync(IEnumerable<Guid> seatIds);
}