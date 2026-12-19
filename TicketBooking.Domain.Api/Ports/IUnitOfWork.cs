namespace TicketBooking.Domain.Api.Ports;

// Ruan të gjitha ndryshimet e një operacioni biznesi në një hap (një transaksion).
public interface IUnitOfWork
{
    Task SaveChangesAsync();
}