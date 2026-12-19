using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface IEventService
{
    Task<Event> CreateAsync(CreateEventCommand command);
    Task<IReadOnlyList<Event>> GetAllAsync();
    Task<Event> GetByIdAsync(Guid id);
    Task<IReadOnlyList<Seat>> GetAvailableSeatsAsync(Guid eventId);
}