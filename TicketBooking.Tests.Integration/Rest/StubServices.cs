using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Integration.Rest;

// Returns prepared entities, or throws Failure when a test sets it.
public sealed class StubServices : IEventService, ICustomerService, IBookingService
{
    public Exception? Failure { get; set; }
    public Event Event { get; set; } = new();
    public Customer Customer { get; set; } = new();
    public Booking Booking { get; set; } = new();

    public CreateEventCommand? EventCommand { get; private set; }
    public CreateCustomerCommand? CustomerCommand { get; private set; }
    public IReadOnlyList<Guid>? ReservedSeatIds { get; private set; }
    public PaymentMethod? PaidWith { get; private set; }

    private Task<T> Result<T>(T value)
        => Failure == null ? Task.FromResult(value) : Task.FromException<T>(Failure);

    Task<Event> IEventService.CreateAsync(CreateEventCommand command)
    {
        EventCommand = command;
        return Result(Event);
    }

    Task<IReadOnlyList<Event>> IEventService.GetAllAsync() => Result<IReadOnlyList<Event>>([Event]);

    Task<Event> IEventService.GetByIdAsync(Guid id) => Result(Event);

    Task<IReadOnlyList<Seat>> IEventService.GetAvailableSeatsAsync(Guid eventId)
        => Result<IReadOnlyList<Seat>>(Event.Seats);

    Task<Customer> ICustomerService.CreateAsync(CreateCustomerCommand command)
    {
        CustomerCommand = command;
        return Result(Customer);
    }

    Task<Customer> ICustomerService.GetByIdAsync(Guid id) => Result(Customer);

    Task<Booking> IBookingService.ReserveAsync(Guid customerId, Guid eventId, IReadOnlyList<Guid> seatIds)
    {
        ReservedSeatIds = seatIds;
        return Result(Booking);
    }

    Task<Booking> IBookingService.PayAsync(Guid bookingId, PaymentMethod method)
    {
        PaidWith = method;
        return Result(Booking);
    }

    Task<Booking> IBookingService.CancelAsync(Guid bookingId) => Result(Booking);

    Task<Booking> IBookingService.GetByIdAsync(Guid id) => Result(Booking);
}
