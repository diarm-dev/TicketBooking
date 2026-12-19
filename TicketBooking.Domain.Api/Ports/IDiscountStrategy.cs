using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

// Të dhënat që i duhen një strategjie për të vendosur nëse zbatohet.
public record DiscountContext(Customer Customer, Event Event, int SeatCount, DateTime Now);

// Një strategji = një rregull zbritjeje (EarlyBird, Student, Group).
public interface IDiscountStrategy
{
    string Name { get; }
    decimal Rate(DiscountContext context);   // 0 nëse nuk zbatohet, p.sh. 0.15 për 15%
}