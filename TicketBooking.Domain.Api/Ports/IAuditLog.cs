namespace TicketBooking.Domain.Api.Ports;

public interface IAuditLog
{
    void Write(string message);
}