using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _events;
    private readonly IUnitOfWork _unitOfWork;

    public EventService(IEventRepository events, IUnitOfWork unitOfWork)
    {
        _events = events;
        _unitOfWork = unitOfWork;
    }

    public async Task<Event> CreateAsync(CreateEventCommand command)
    {
        Validate(command);

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            Date = command.Date,
            Venue = command.Venue,
            Type = command.Type
        };

        AddSeats(ev, command.Seats);

        await _events.AddAsync(ev);
        await _unitOfWork.SaveChangesAsync();
        return ev;
    }

    public Task<IReadOnlyList<Event>> GetAllAsync()
        => _events.GetAllAsync();

    public async Task<Event> GetByIdAsync(Guid id)
    {
        return await _events.GetByIdAsync(id)
            ?? throw new NotFoundException("event not found");
    }

    public async Task<IReadOnlyList<Seat>> GetAvailableSeatsAsync(Guid eventId)
    {
        if (!await _events.ExistsAsync(eventId))
            throw new NotFoundException("event not found");

        var seats = await _events.GetAvailableSeatsAsync(eventId);
        return seats.OrderBy(s => s.Number).ToList();
    }

    private static void Validate(CreateEventCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.Name) || string.IsNullOrWhiteSpace(command.Venue))
            throw new ValidationException("name and venue are required");
        if (command.Seats == null || command.Seats.Count == 0)
            throw new ValidationException("at least one seat group is required");
        foreach (var group in command.Seats)
        {
            if (group.Count <= 0 || group.Price < 0)
                throw new ValidationException("seat group count must be > 0 and price >= 0");
        }
    }

    private static void AddSeats(Event ev, IReadOnlyList<SeatGroupCommand> groups)
    {
        var number = 1;
        foreach (var group in groups)
        {
            for (var i = 0; i < group.Count; i++)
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
    }
}