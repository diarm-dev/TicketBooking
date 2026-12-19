using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Commands;

public record SeatGroupCommand(SeatCategory Category, int Count, decimal Price);

public record CreateEventCommand(
    string Name,
    DateTime Date,
    string Venue,
    EventType Type,
    IReadOnlyList<SeatGroupCommand> Seats);

public record CreateCustomerCommand(
    string FullName,
    string Email,
    string? Phone,
    bool IsStudent);